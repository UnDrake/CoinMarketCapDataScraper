using CoinMarketCapScraper.Application.Abstractions;
using CoinMarketCapScraper.Application.Contracts.Token;
using CoinMarketCapScraper.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Text;

namespace CoinMarketCapScraper.Infrastructure.Services
{
    public sealed class SqliteTokenUpsert : ITokenUpsert
    {
        private readonly AppDbContext _db;
        private readonly ILogger<SqliteTokenUpsert> _log;

        public SqliteTokenUpsert(AppDbContext db, ILogger<SqliteTokenUpsert> log)
        {
            _db = db;
            _log = log;
        }

        // Deduplicates/validates incoming tokens and upserts them in SQLite.
        public async Task UpsertAsync(IReadOnlyList<TokenDto> tokens, DateTime nowUtc, CancellationToken ct = default)
        {
            var sw = Stopwatch.StartNew(); // measure DB part only
            var now = nowUtc;

            // Remove invalid rows and deduplicate by CmcId.
            var incoming = tokens
                .Where(t => t is not null && t.CmcId > 0)
                .Where(t => !string.IsNullOrWhiteSpace(t.Name) && !string.IsNullOrWhiteSpace(t.Symbol))
                .GroupBy(t => t.CmcId)
                .Select(g => g.First())
                .ToList();

            if (incoming.Count == 0)
            {
                _log.LogWarning("Upsert skipped: no valid tokens.");
                return;
            }

            // SQLite param limit.
            const int batchSize = 100;

            _log.LogInformation("Upsert started: raw={RawCount} valid={ValidCount} batchSize={BatchSize}.",
                tokens.Count, incoming.Count, batchSize);

            await using var efTx = await _db.Database.BeginTransactionAsync(ct); // keep all batches atomic

            var conn = _db.Database.GetDbConnection();
            var openedHere = conn.State != ConnectionState.Open;

            if (openedHere)
                await conn.OpenAsync(ct); // reuse EF connection for performance/locking consistency

            try
            {
                var adoTx = _db.Database.CurrentTransaction?.GetDbTransaction();

                var batches = (incoming.Count + batchSize - 1) / batchSize;

                for (int i = 0, b = 1; i < incoming.Count; i += batchSize, b++)
                {
                    ct.ThrowIfCancellationRequested();

                    var batch = incoming.Skip(i).Take(batchSize).ToList();

                    await UpsertBatchSqliteAsync(conn, adoTx, batch, now, ct);

                    _log.LogDebug("Upsert batch {Batch}/{Batches} applied (rows={Rows}).", b, batches, batch.Count);
                }

                await efTx.CommitAsync(ct);

                sw.Stop();
                _log.LogInformation("Upsert finished: rows={Rows} in {ElapsedMs} ms.",
                    incoming.Count, sw.ElapsedMilliseconds);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                sw.Stop();
                _log.LogWarning("Upsert canceled: after {ElapsedMs} ms.", sw.ElapsedMilliseconds);
                throw;
            }
            catch (Exception ex)
            {
                sw.Stop();
                _log.LogError(ex, "Upsert failed: after {ElapsedMs} ms.", sw.ElapsedMilliseconds);
                throw;
            }
            finally
            {
                if (openedHere)
                    await conn.CloseAsync(); // do not leak connection state
            }
        }

        // Executes one batched upsert statement for SQLite.
        private static async Task UpsertBatchSqliteAsync(
            DbConnection conn,
            DbTransaction? tx,
            List<TokenDto> batch,
            DateTime nowUtc,
            CancellationToken ct)
        {
            if (batch.Count == 0)
                return;

            var sb = new StringBuilder();
            sb.AppendLine("INSERT INTO Tokens (CmcId, Name, Symbol, PriceUsd, MarketCapUsd, Volume24hUsd, Change24hPercent, UpdatedAtUtc)");
            sb.Append("VALUES ");

            for (int i = 0; i < batch.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append($"(@cmcId{i}, @name{i}, @symbol{i}, @price{i}, @mcap{i}, @vol{i}, @chg{i}, @upd{i})");
            }

            sb.AppendLine();
            sb.AppendLine("ON CONFLICT(CmcId) DO UPDATE SET");
            sb.AppendLine("  Name = excluded.Name,");
            sb.AppendLine("  Symbol = excluded.Symbol,");
            sb.AppendLine("  PriceUsd = excluded.PriceUsd,");
            sb.AppendLine("  MarketCapUsd = excluded.MarketCapUsd,");
            sb.AppendLine("  Volume24hUsd = excluded.Volume24hUsd,");
            sb.AppendLine("  Change24hPercent = excluded.Change24hPercent,");
            sb.AppendLine("  UpdatedAtUtc = excluded.UpdatedAtUtc;");

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = sb.ToString();
            cmd.Transaction = tx; // ensure command participates in EF transaction

            for (int i = 0; i < batch.Count; i++)
            {
                var t = batch[i];

                Add(cmd, $"@cmcId{i}", t.CmcId);
                Add(cmd, $"@name{i}", t.Name);
                Add(cmd, $"@symbol{i}", t.Symbol);

                // Decimals stored as REAL in SQLite per EF conversion.
                Add(cmd, $"@price{i}", (double)t.PriceUsd);
                Add(cmd, $"@mcap{i}", (double)t.MarketCapUsd);
                Add(cmd, $"@vol{i}", (double)t.Volume24hUsd);
                Add(cmd, $"@chg{i}", (double)t.Change24hPercent);

                Add(cmd, $"@upd{i}", nowUtc);
            }

            await cmd.ExecuteNonQueryAsync(ct);

            static void Add(DbCommand cmd, string name, object value)
            {
                var p = cmd.CreateParameter();
                p.ParameterName = name;
                p.Value = value;
                cmd.Parameters.Add(p);
            }
        }
    }
}

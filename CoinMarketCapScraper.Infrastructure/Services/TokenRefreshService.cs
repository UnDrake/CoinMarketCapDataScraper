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
    public sealed class TokenRefreshService : ITokenRefreshService
    {
        private readonly ICoinMarketCapJsonScraper _jsonScraper;
        private readonly ICoinMarketCapHtmlScraper _htmlScraper;
        private readonly ITokenUpsert _upsert;
        private readonly ILogger<TokenRefreshService> _log;

        public TokenRefreshService(
            ICoinMarketCapJsonScraper jsonScraper,
            ICoinMarketCapHtmlScraper htmlScraper,
            ITokenUpsert upsert,
            ILogger<TokenRefreshService> log)
        {
            _jsonScraper = jsonScraper;
            _htmlScraper = htmlScraper;
            _upsert = upsert;
            _log = log;
        }

        // Refreshes tokens from HTML scraper and upserts into DB.
        public async Task RefreshFromHtmlAsync(CancellationToken ct = default)
        {
            var sw = Stopwatch.StartNew(); // measure refresh latency

            _log.LogInformation("Refresh (HTML) started.");

            try
            {
                var tokens = await _htmlScraper.GetAllTokensAsync(ct);

                _log.LogInformation("Refresh (HTML) scraped {Count} tokens.", tokens.Count);

                await _upsert.UpsertAsync(tokens, DateTime.UtcNow, ct);

                sw.Stop();
                _log.LogInformation("Refresh (HTML) finished in {ElapsedMs} ms.", sw.ElapsedMilliseconds);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                sw.Stop();
                _log.LogWarning("Refresh (HTML) canceled after {ElapsedMs} ms.", sw.ElapsedMilliseconds);
                throw;
            }
            catch (Exception ex)
            {
                sw.Stop();
                _log.LogError(ex, "Refresh (HTML) failed after {ElapsedMs} ms.", sw.ElapsedMilliseconds);
                throw;
            }
        }

        // Refreshes tokens from JSON scraper and upserts into DB.
        public async Task RefreshFromJsonAsync(CancellationToken ct = default)
        {
            var sw = Stopwatch.StartNew(); // measure refresh latency

            _log.LogInformation("Refresh (JSON) started.");

            try
            {
                var tokens = await _jsonScraper.GetAllTokensAsync(ct);

                _log.LogInformation("Refresh (JSON) scraped {Count} tokens.", tokens.Count);

                await _upsert.UpsertAsync(tokens, DateTime.UtcNow, ct);

                sw.Stop();
                _log.LogInformation("Refresh (JSON) finished in {ElapsedMs} ms.", sw.ElapsedMilliseconds);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                sw.Stop();
                _log.LogWarning("Refresh (JSON) canceled after {ElapsedMs} ms.", sw.ElapsedMilliseconds);
                throw;
            }
            catch (Exception ex)
            {
                sw.Stop();
                _log.LogError(ex, "Refresh (JSON) failed after {ElapsedMs} ms.", sw.ElapsedMilliseconds);
                throw;
            }
        }
    }
}

using CoinMarketCapScraper.Application.Contracts.Token;
using CoinMarketCapScraper.Infrastructure.Persistence;
using CoinMarketCapScraper.Infrastructure.Persistence.Entities;
using CoinMarketCapScraper.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CoinMarketCapScraper.UnitTests
{
    public sealed class SqliteTokenUpsertTests
    {
        private static AppDbContext CreateDb(SqliteConnection conn)
        {
            var opt = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(conn)
                .Options;

            var db = new AppDbContext(opt);
            db.Database.EnsureCreated();
            return db;
        }

        [Fact]
        public async Task UpsertAsync_Should_Insert_New_Tokens()
        {
            using var conn = new SqliteConnection("DataSource=:memory:");
            await conn.OpenAsync();

            await using var db = CreateDb(conn);

            var upsert = new SqliteTokenUpsert(db, NullLogger<SqliteTokenUpsert>.Instance);

            var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            await upsert.UpsertAsync(new List<TokenDto>
        {
            new() { CmcId = 1, Name = "Bitcoin", Symbol = "BTC", PriceUsd = 1, MarketCapUsd = 2, Volume24hUsd = 3, Change24hPercent = 4 },
            new() { CmcId = 2, Name = "Ethereum", Symbol = "ETH", PriceUsd = 10, MarketCapUsd = 20, Volume24hUsd = 30, Change24hPercent = 40 }
        }, now);

            var rows = await db.Tokens.OrderBy(x => x.CmcId).ToListAsync();

            rows.Should().HaveCount(2);
            rows[0].Symbol.Should().Be("BTC");
            rows[1].Symbol.Should().Be("ETH");
            rows.All(x => x.UpdatedAtUtc == now).Should().BeTrue();
        }

        [Fact]
        public async Task UpsertAsync_Should_Deduplicate_By_CmcId()
        {
            using var conn = new SqliteConnection("DataSource=:memory:");
            await conn.OpenAsync();

            await using var db = CreateDb(conn);

            var upsert = new SqliteTokenUpsert(db, NullLogger<SqliteTokenUpsert>.Instance);

            var now = new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc);

            // Два записи з однаковим CmcId (як у твоєму коді: GroupBy + First())
            await upsert.UpsertAsync(new List<TokenDto>
        {
            new() { CmcId = 10, Name = "First", Symbol = "AAA", PriceUsd = 1, MarketCapUsd = 1, Volume24hUsd = 1, Change24hPercent = 1 },
            new() { CmcId = 10, Name = "Second", Symbol = "BBB", PriceUsd = 2, MarketCapUsd = 2, Volume24hUsd = 2, Change24hPercent = 2 }
        }, now);

            var row = await db.Tokens.SingleAsync(x => x.CmcId == 10);

            // Якщо ти використовуєш First() — очікуємо "First/AAA".
            row.Name.Should().Be("First");
            row.Symbol.Should().Be("AAA");
        }
    }
}

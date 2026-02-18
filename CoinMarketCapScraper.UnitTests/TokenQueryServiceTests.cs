using CoinMarketCapScraper.Application.Contracts.Query;
using CoinMarketCapScraper.Infrastructure.Persistence.Entities;
using CoinMarketCapScraper.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace CoinMarketCapScraper.UnitTests
{
    public sealed class TokenQueryServiceTests
    {
        [Fact]
        public async Task GetOffsetAsync_Should_Return_Paged_Results()
        {
            using var db = TestDbFactory.CreateContext();

            db.Tokens.AddRange(
                new Token { CmcId = 1, Name = "Bitcoin", Symbol = "BTC", PriceUsd = 10, MarketCapUsd = 100, Volume24hUsd = 1, Change24hPercent = 1, UpdatedAtUtc = DateTime.UtcNow },
                new Token { CmcId = 2, Name = "Ethereum", Symbol = "ETH", PriceUsd = 20, MarketCapUsd = 200, Volume24hUsd = 2, Change24hPercent = 2, UpdatedAtUtc = DateTime.UtcNow },
                new Token { CmcId = 3, Name = "Solana", Symbol = "SOL", PriceUsd = 30, MarketCapUsd = 300, Volume24hUsd = 3, Change24hPercent = 3, UpdatedAtUtc = DateTime.UtcNow }
            );

            await db.SaveChangesAsync();

            var service = new TokenQueryService(db, NullLogger<TokenQueryService>.Instance);

            var result = await service.GetOffsetAsync(new TokenQueryParameters
            {
                Offset = 1,
                Limit = 1,
                SortBy = TokenSortBy.Name,
                Descending = false
            });

            result.Total.Should().Be(3);
            result.Items[0].Name.Should().Be("Ethereum");
        }

        [Fact]
        public async Task GetOffsetAsync_Should_Filter_By_Search_In_Name_Or_Symbol()
        {
            using var db = TestDbFactory.CreateContext();

            db.Tokens.AddRange(
                new Token { CmcId = 1, Name = "Bitcoin", Symbol = "BTC", PriceUsd = 10, MarketCapUsd = 100, Volume24hUsd = 1, Change24hPercent = 1, UpdatedAtUtc = DateTime.UtcNow },
                new Token { CmcId = 2, Name = "Ethereum", Symbol = "ETH", PriceUsd = 20, MarketCapUsd = 200, Volume24hUsd = 2, Change24hPercent = 2, UpdatedAtUtc = DateTime.UtcNow },
                new Token { CmcId = 3, Name = "Solana", Symbol = "SOL", PriceUsd = 30, MarketCapUsd = 300, Volume24hUsd = 3, Change24hPercent = 3, UpdatedAtUtc = DateTime.UtcNow }
            );

            await db.SaveChangesAsync();

            var service = new TokenQueryService(db, NullLogger<TokenQueryService>.Instance);

            var result = await service.GetOffsetAsync(new TokenQueryParameters
            {
                Offset = 0,
                Limit = 100,
                Search = "ETH",
                SortBy = TokenSortBy.Name,
                Descending = false
            });

            result.Total.Should().Be(1);
            result.Items.Should().HaveCount(1);
            result.Items[0].Symbol.Should().Be("ETH");
        }

        [Fact]
        public async Task GetOffsetAsync_Should_Filter_By_Name_And_Symbol()
        {
            using var db = TestDbFactory.CreateContext();

            db.Tokens.AddRange(
                new Token { CmcId = 1, Name = "Bitcoin", Symbol = "BTC", PriceUsd = 10, MarketCapUsd = 100, Volume24hUsd = 1, Change24hPercent = 1, UpdatedAtUtc = DateTime.UtcNow },
                new Token { CmcId = 2, Name = "Ethereum", Symbol = "ETH", PriceUsd = 20, MarketCapUsd = 200, Volume24hUsd = 2, Change24hPercent = 2, UpdatedAtUtc = DateTime.UtcNow }
            );

            await db.SaveChangesAsync();

            var service = new TokenQueryService(db, NullLogger<TokenQueryService>.Instance);

            var result = await service.GetOffsetAsync(new TokenQueryParameters
            {
                Offset = 0,
                Limit = 100,
                Name = "Bit",
                Symbol = "BT",
                SortBy = TokenSortBy.Name,
                Descending = false
            });

            result.Total.Should().Be(1);
            result.Items.Should().HaveCount(1);
            result.Items[0].Name.Should().Be("Bitcoin");
            result.Items[0].Symbol.Should().Be("BTC");
        }

        [Fact]
        public async Task GetOffsetAsync_Should_Filter_By_Price_Range()
        {
            using var db = TestDbFactory.CreateContext();

            db.Tokens.AddRange(
                new Token { CmcId = 1, Name = "A", Symbol = "A", PriceUsd = 10, MarketCapUsd = 100, Volume24hUsd = 1, Change24hPercent = 1, UpdatedAtUtc = DateTime.UtcNow },
                new Token { CmcId = 2, Name = "B", Symbol = "B", PriceUsd = 20, MarketCapUsd = 200, Volume24hUsd = 2, Change24hPercent = 2, UpdatedAtUtc = DateTime.UtcNow },
                new Token { CmcId = 3, Name = "C", Symbol = "C", PriceUsd = 30, MarketCapUsd = 300, Volume24hUsd = 3, Change24hPercent = 3, UpdatedAtUtc = DateTime.UtcNow }
            );

            await db.SaveChangesAsync();

            var service = new TokenQueryService(db, NullLogger<TokenQueryService>.Instance);

            var result = await service.GetOffsetAsync(new TokenQueryParameters
            {
                MinPriceUsd = 15,
                MaxPriceUsd = 25,
                SortBy = TokenSortBy.PriceUsd,
                Descending = false
            });

            result.Total.Should().Be(1);
            result.Items.Should().HaveCount(1);
            result.Items[0].Name.Should().Be("B");
        }

        [Fact]
        public async Task GetOffsetAsync_Should_Filter_By_Updated_Range()
        {
            using var db = TestDbFactory.CreateContext();

            var now = DateTime.UtcNow;

            db.Tokens.AddRange(
                new Token { CmcId = 1, Name = "Old", Symbol = "O", PriceUsd = 1, MarketCapUsd = 1, Volume24hUsd = 1, Change24hPercent = 1, UpdatedAtUtc = now.AddDays(-10) },
                new Token { CmcId = 2, Name = "New", Symbol = "N", PriceUsd = 1, MarketCapUsd = 1, Volume24hUsd = 1, Change24hPercent = 1, UpdatedAtUtc = now }
            );

            await db.SaveChangesAsync();

            var service = new TokenQueryService(db, NullLogger<TokenQueryService>.Instance);

            var result = await service.GetOffsetAsync(new TokenQueryParameters
            {
                UpdatedFromUtc = now.AddDays(-1),
                SortBy = TokenSortBy.UpdatedAtUtc,
                Descending = false
            });

            result.Total.Should().Be(1);
            result.Items.Should().HaveCount(1);
            result.Items[0].Name.Should().Be("New");
        }

        [Fact]
        public async Task GetCursorAsync_Should_Return_Continuation_Page()
        {
            using var db = TestDbFactory.CreateContext();

            db.Tokens.AddRange(
                new Token { CmcId = 1, Name = "A", Symbol = "A", PriceUsd = 10, MarketCapUsd = 1, Volume24hUsd = 1, Change24hPercent = 1, UpdatedAtUtc = DateTime.UtcNow },
                new Token { CmcId = 2, Name = "B", Symbol = "B", PriceUsd = 20, MarketCapUsd = 1, Volume24hUsd = 1, Change24hPercent = 1, UpdatedAtUtc = DateTime.UtcNow },
                new Token { CmcId = 3, Name = "C", Symbol = "C", PriceUsd = 30, MarketCapUsd = 1, Volume24hUsd = 1, Change24hPercent = 1, UpdatedAtUtc = DateTime.UtcNow }
            );

            await db.SaveChangesAsync();

            var service = new TokenQueryService(db, NullLogger<TokenQueryService>.Instance);

            var first = await service.GetCursorAsync(new TokenCursorQueryParameters
            {
                Limit = 2,
                SortBy = TokenSortBy.PriceUsd,
                Descending = false
            });

            first.Items.Should().HaveCount(2);
            first.Items[0].Name.Should().Be("A");
            first.Items[1].Name.Should().Be("B");
            first.NextSearchAfterToken.Should().NotBeNull();

            var second = await service.GetCursorAsync(new TokenCursorQueryParameters
            {
                Limit = 2,
                SortBy = TokenSortBy.PriceUsd,
                Descending = false,
                SearchAfterToken = first.NextSearchAfterToken
            });

            second.Items.Should().HaveCount(1);
            second.Items[0].Name.Should().Be("C");
        }

        [Fact]
        public async Task GetCursorAsync_Should_Throw_When_SortBy_Mismatch()
        {
            using var db = TestDbFactory.CreateContext();

            db.Tokens.Add(
                new Token { CmcId = 1, Name = "A", Symbol = "A", PriceUsd = 10, MarketCapUsd = 1, Volume24hUsd = 1, Change24hPercent = 1, UpdatedAtUtc = DateTime.UtcNow }
            );

            await db.SaveChangesAsync();

            var service = new TokenQueryService(db, NullLogger<TokenQueryService>.Instance);

            var first = await service.GetCursorAsync(new TokenCursorQueryParameters
            {
                Limit = 1,
                SortBy = TokenSortBy.PriceUsd
            });

            Func<Task> act = async () =>
            {
                await service.GetCursorAsync(new TokenCursorQueryParameters
                {
                    Limit = 1,
                    SortBy = TokenSortBy.Name, 
                    SearchAfterToken = first.NextSearchAfterToken
                });
            };

            await act.Should().ThrowAsync<ArgumentException>();
        }
    }
}

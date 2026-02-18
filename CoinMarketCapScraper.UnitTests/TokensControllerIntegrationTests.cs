using CoinMarketCapScraper.Infrastructure.Persistence;
using CoinMarketCapScraper.Infrastructure.Persistence.Entities;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text.Json;

namespace CoinMarketCapScraper.UnitTests
{
    public sealed class TokensControllerIntegrationTests : IClassFixture<ApiFactory>
    {
        private readonly ApiFactory _factory;

        public TokensControllerIntegrationTests(ApiFactory factory) => _factory = factory;

        [Fact]
        public async Task GetTokens_Should_Return_200_And_Items()
        {
            // seed DB
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Tokens.Add(new Token
                {
                    CmcId = 1,
                    Name = "Bitcoin",
                    Symbol = "BTC",
                    PriceUsd = 1,
                    MarketCapUsd = 1,
                    Volume24hUsd = 1,
                    Change24hPercent = 1,
                    UpdatedAtUtc = DateTime.UtcNow
                });
                await db.SaveChangesAsync();
            }

            var client = _factory.CreateClient();

            var resp = await client.GetAsync("/tokens?offset=0&limit=10&sortBy=Name&descending=false");

            resp.StatusCode.Should().Be(HttpStatusCode.OK);

            var json = await resp.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            doc.RootElement.TryGetProperty("items", out var items).Should().BeTrue();
            items.GetArrayLength().Should().BeGreaterThan(0);
        }
    }
}
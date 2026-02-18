using CoinMarketCapScraper.Application.Abstractions;
using CoinMarketCapScraper.Application.Contracts.Token;
using CoinMarketCapScraper.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace CoinMarketCapScraper.UnitTests
{
    public sealed class RefreshControllerIntegrationTests
    {
        [Fact]
        public async Task RefreshJson_Should_Insert_Tokens_Into_Db()
        {
            var factory = new ApiFactory
            {
                ConfigureTestServices = services =>
                {
                    RemoveIfExists<ICoinMarketCapJsonScraper>(services);
                    services.AddScoped<ICoinMarketCapJsonScraper>(_ => new FakeJsonScraper());
                }
            };

            var client = factory.CreateClient();

            var resp = await client.PostAsync("/refresh/json", content: null);
            resp.StatusCode.Should().Be(HttpStatusCode.OK);

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var rows = db.Tokens.OrderBy(t => t.CmcId).ToList();
            rows.Should().HaveCount(2);
            rows[0].CmcId.Should().Be(100);
            rows[0].Symbol.Should().Be("AAA");
            rows[1].CmcId.Should().Be(200);
            rows[1].Symbol.Should().Be("BBB");
        }

        [Fact]
        public async Task RefreshHtml_Should_Insert_Tokens_Into_Db()
        {
            var factory = new ApiFactory
            {
                ConfigureTestServices = services =>
                {
                    RemoveIfExists<ICoinMarketCapHtmlScraper>(services);
                    services.AddScoped<ICoinMarketCapHtmlScraper>(_ => new FakeHtmlScraper());
                }
            };

            var client = factory.CreateClient();

            var resp = await client.PostAsync("/refresh/html", content: null);
            resp.StatusCode.Should().Be(HttpStatusCode.OK);

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var rows = db.Tokens.OrderBy(t => t.CmcId).ToList();
            rows.Should().HaveCount(1);
            rows[0].CmcId.Should().Be(300);
            rows[0].Symbol.Should().Be("CCC");
        }

        private static void RemoveIfExists<T>(IServiceCollection services)
        {
            var d = services.SingleOrDefault(x => x.ServiceType == typeof(T));
            if (d is not null) services.Remove(d);
        }

        private sealed class FakeJsonScraper : ICoinMarketCapJsonScraper
        {
            public Task<IReadOnlyList<TokenDto>> GetAllTokensAsync(CancellationToken ct = default)
                => Task.FromResult<IReadOnlyList<TokenDto>>(new List<TokenDto>
                {
                new() { CmcId = 100, Name = "Alpha", Symbol = "AAA", PriceUsd = 1, MarketCapUsd = 2, Volume24hUsd = 3, Change24hPercent = 4 },
                new() { CmcId = 200, Name = "Beta",  Symbol = "BBB", PriceUsd = 10, MarketCapUsd = 20, Volume24hUsd = 30, Change24hPercent = 40 }
                });
        }

        private sealed class FakeHtmlScraper : ICoinMarketCapHtmlScraper
        {
            public Task<IReadOnlyList<TokenDto>> GetAllTokensAsync(CancellationToken ct = default)
                => Task.FromResult<IReadOnlyList<TokenDto>>(new List<TokenDto>
                {
                new() { CmcId = 300, Name = "Gamma", Symbol = "CCC", PriceUsd = 5, MarketCapUsd = 6, Volume24hUsd = 7, Change24hPercent = 8 }
                });
        }
    }
}

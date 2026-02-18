using CoinMarketCapScraper.Application.Abstractions;
using CoinMarketCapScraper.Application.Contracts.Token;
using CoinMarketCapScraper.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CoinMarketCapScraper.UnitTests
{
    public sealed class TokenRefreshServiceTests
    {
        [Fact]
        public async Task RefreshFromJsonAsync_Should_Call_JsonScraper_And_Upsert()
        {
            var json = new Mock<ICoinMarketCapJsonScraper>();
            var html = new Mock<ICoinMarketCapHtmlScraper>();
            var upsert = new Mock<ITokenUpsert>();

            var tokens = new List<TokenDto>
            {
                new() { CmcId = 1, Name = "Bitcoin", Symbol = "BTC" }
            };

            json.Setup(x => x.GetAllTokensAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(tokens);

            var svc = new TokenRefreshService(
                json.Object,
                html.Object,
                upsert.Object,
                NullLogger<TokenRefreshService>.Instance);

            await svc.RefreshFromJsonAsync();

            json.Verify(x => x.GetAllTokensAsync(It.IsAny<CancellationToken>()), Times.Once);
            upsert.Verify(x => x.UpsertAsync(tokens, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);

            html.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task RefreshFromHtmlAsync_Should_Call_HtmlScraper_And_Upsert()
        {
            var json = new Mock<ICoinMarketCapJsonScraper>();
            var html = new Mock<ICoinMarketCapHtmlScraper>();
            var upsert = new Mock<ITokenUpsert>();

            var tokens = new List<TokenDto>
        {
            new() { CmcId = 2, Name = "Ethereum", Symbol = "ETH" }
        };

            html.Setup(x => x.GetAllTokensAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(tokens);

            var svc = new TokenRefreshService(
                json.Object,
                html.Object,
                upsert.Object,
                NullLogger<TokenRefreshService>.Instance);

            await svc.RefreshFromHtmlAsync();

            html.Verify(x => x.GetAllTokensAsync(It.IsAny<CancellationToken>()), Times.Once);
            upsert.Verify(x => x.UpsertAsync(tokens, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);

            json.VerifyNoOtherCalls();
        }
    }
}

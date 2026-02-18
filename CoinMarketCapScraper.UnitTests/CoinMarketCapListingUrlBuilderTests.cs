using CoinMarketCapScraper.Infrastructure.Scraping.CoinMarketCap;
using FluentAssertions;

namespace CoinMarketCapScraper.UnitTests
{
    public sealed class CoinMarketCapListingUrlBuilderTests
    {
        [Fact]
        public void BuildListingUrl_Should_Return_Correct_Url()
        {
            var url = CoinMarketCapListingUrlBuilder.BuildListingUrl(1, 100);

            url.Should().Be(
                "https://api.coinmarketcap.com/data-api/v3/cryptocurrency/listing?start=1&limit=100");
        }

        [Fact]
        public void BuildListingUrl_Should_Clamp_Start_To_Min_1()
        {
            var url = CoinMarketCapListingUrlBuilder.BuildListingUrl(0, 100);

            url.Should().Contain("start=1");
        }

        [Fact]
        public void BuildListingUrl_Should_Clamp_Limit_To_Min_1()
        {
            var url = CoinMarketCapListingUrlBuilder.BuildListingUrl(1, 0);

            url.Should().Contain("limit=1");
        }

        [Fact]
        public void BuildListingUrl_Should_Contain_Correct_Base_Path()
        {
            var url = CoinMarketCapListingUrlBuilder.BuildListingUrl(5, 10);

            url.Should().StartWith("https://api.coinmarketcap.com/");
            url.Should().Contain("/data-api/v3/cryptocurrency/listing");
        }
    }
}

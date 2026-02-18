using CoinMarketCapScraper.Infrastructure.Scraping.CoinMarketCap;
using FluentAssertions;
using System.Text;

namespace CoinMarketCapScraper.UnitTests
{
    public sealed class CoinMarketCapListingJsonParserTests
    {
        private static MemoryStream StreamFrom(string json)
            => new MemoryStream(Encoding.UTF8.GetBytes(json));

        [Fact]
        public async Task ParseListingAsync_Should_Parse_Valid_Token()
        {
            var json = """
        {
          "data": {
            "cryptoCurrencyList": [
              {
                "id": 1,
                "name": "Bitcoin",
                "symbol": "BTC",
                "quotes": [
                  {
                    "price": 123.45,
                    "marketCap": 1000,
                    "volume24h": 500,
                    "percentChange24h": 2.5
                  }
                ]
              }
            ]
          }
        }
        """;

            var result = await CoinMarketCapListingJsonParser.ParseListingAsync(
                StreamFrom(json),
                default);

            result.Should().HaveCount(1);

            var token = result[0];
            token.CmcId.Should().Be(1);
            token.Name.Should().Be("Bitcoin");
            token.Symbol.Should().Be("BTC");
            token.PriceUsd.Should().Be(123.45m);
            token.MarketCapUsd.Should().Be(1000m);
            token.Volume24hUsd.Should().Be(500m);
            token.Change24hPercent.Should().Be(2.5m);
        }

        [Fact]
        public async Task ParseListingAsync_Should_Return_Empty_When_No_Data()
        {
            var json = """{ "data": { "cryptoCurrencyList": [] } }""";

            var result = await CoinMarketCapListingJsonParser.ParseListingAsync(
                StreamFrom(json),
                default);

            result.Should().BeEmpty();
        }

        [Fact]
        public async Task ParseListingAsync_Should_Skip_Invalid_Id()
        {
            var json = """
        {
          "data": {
            "cryptoCurrencyList": [
              {
                "id": 0,
                "name": "Bad",
                "symbol": "BAD"
              }
            ]
          }
        }
        """;

            var result = await CoinMarketCapListingJsonParser.ParseListingAsync(
                StreamFrom(json),
                default);

            result.Should().BeEmpty();
        }

        [Fact]
        public async Task ParseListingAsync_Should_Default_To_Zero_When_Quotes_Missing()
        {
            var json = """
        {
          "data": {
            "cryptoCurrencyList": [
              {
                "id": 10,
                "name": "NoQuote",
                "symbol": "NQ"
              }
            ]
          }
        }
        """;

            var result = await CoinMarketCapListingJsonParser.ParseListingAsync(
                StreamFrom(json),
                default);

            result.Should().HaveCount(1);

            var token = result[0];
            token.PriceUsd.Should().Be(0);
            token.MarketCapUsd.Should().Be(0);
            token.Volume24hUsd.Should().Be(0);
            token.Change24hPercent.Should().Be(0);
        }

        [Fact]
        public async Task ParseListingAsync_Should_Handle_String_Numbers()
        {
            var json = """
        {
          "data": {
            "cryptoCurrencyList": [
              {
                "id": "123",
                "name": "StringCoin",
                "symbol": "SC",
                "quotes": [
                  {
                    "price": "1.5",
                    "marketCap": "2000",
                    "volume24h": "100",
                    "percentChange24h": "3.5"
                  }
                ]
              }
            ]
          }
        }
        """;

            var result = await CoinMarketCapListingJsonParser.ParseListingAsync(
                StreamFrom(json),
                default);

            result.Should().HaveCount(1);
            result[0].CmcId.Should().Be(123);
            result[0].PriceUsd.Should().Be(1.5m);
            result[0].MarketCapUsd.Should().Be(2000m);
            result[0].Volume24hUsd.Should().Be(100m);
            result[0].Change24hPercent.Should().Be(3.5m);
        }
    }
}

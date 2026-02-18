using CoinMarketCapScraper.Infrastructure.Scraping.CoinMarketCap;
using FluentAssertions;

namespace CoinMarketCapScraper.UnitTests
{
    public sealed class CoinMarketCapNumberParserTests
    {
        public static TheoryData<string, decimal> ParseUsdCases => new()
        {
            { "$0", 0m },
            { "$1", 1m },
            { "$1,234", 1234m },
            { "$1,234.56", 1234.56m },
            { "US$1,234.56", 1234.56m },
            { "  $  1,234.56  ", 1234.56m },
            { "1.2K", 1200m },
            { "3.4M", 3_400_000m },
            { "5B", 5_000_000_000m },
            { "7T", 7_000_000_000_000m },
            { "", 0m },
            { "   ", 0m },
            { "n/a", 0m }
        };

        [Theory]
        [MemberData(nameof(ParseUsdCases))]
        public void ParseUsd_Should_Parse_Common_Formats(string raw, decimal expected)
        {
            var actual = CoinMarketCapNumberParser.ParseUsd(raw);
            actual.Should().Be(expected);
        }

        public static TheoryData<string, decimal> ParsePercentCases => new()
        {
            { "0%", 0m },
            { "12.34%", 12.34m },
            { "-0.5%", -0.5m },
            { "<0.01%", 0.01m },
            { "0,12%", 0.12m },
            { "", 0m },
            { "   ", 0m },
            { "n/a", 0m }
        };

        [Theory]
        [MemberData(nameof(ParsePercentCases))]
        public void ParsePercent_Should_Parse_Common_Formats(string raw, decimal expected)
        {
            var actual = CoinMarketCapNumberParser.ParsePercent(raw);
            actual.Should().Be(expected);
        }

        [Fact]
        public void Normalize_Should_Remove_Nbsp_And_Collapse_Whitespace()
        {
            var raw = "  A\u00A0\u00A0B   C \n  D ";
            var norm = CoinMarketCapNumberParser.Normalize(raw);

            norm.Should().Be("A B C D");
        }
    }
}

using CoinMarketCapScraper.Infrastructure.Formatting;
using FluentAssertions;

namespace CoinMarketCapScraper.UnitTests
{
    public sealed class CmcFormatTests
    {
        [Fact]
        public void UsdInt_Should_Format_With_Grouping()
        {
            var result = CmcFormat.UsdInt(1234567);

            result.Should().Be("$1,234,567");
        }

        [Fact]
        public void UsdInt_Should_Return_Zero_Correctly()
        {
            CmcFormat.UsdInt(0).Should().Be("$0");
        }

        [Fact]
        public void Price_Should_Preserve_Fractional_Precision()
        {
            var result = CmcFormat.Price(0.00001234m);

            result.Should().Be("$0.00001234");
        }

        [Fact]
        public void Price_Should_Not_Remove_Decimals()
        {
            var result = CmcFormat.Price(123.4500m);

            result.Should().Be("$123.45");
        }

        [Fact]
        public void Percent_Should_Format_Positive_Value()
        {
            var result = CmcFormat.Percent(12.34m);

            result.Should().Be("12.34%");
        }

        [Fact]
        public void Percent_Should_Format_Negative_Value()
        {
            var result = CmcFormat.Percent(-0.5m);

            result.Should().Be("-0.5%");
        }

        [Fact]
        public void Percent_Should_Return_Zero_Correctly()
        {
            CmcFormat.Percent(0).Should().Be("0%");
        }
    }
}

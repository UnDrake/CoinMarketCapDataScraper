using CoinMarketCapScraper.Application.Contracts.Query;
using CoinMarketCapScraper.Infrastructure.Paging;
using FluentAssertions;

namespace CoinMarketCapScraper.UnitTests
{
    public sealed class SearchAfterTokenCodecTests
    {
        [Fact]
        public void Encode_Then_TryDecode_Should_Roundtrip()
        {
            var sortBy = TokenSortBy.PriceUsd;
            var desc = true;
            var lastValue = "123.45";
            var lastId = 999L;

            var token = SearchAfterTokenCodec.Encode(sortBy, desc, lastValue, lastId);

            var ok = SearchAfterTokenCodec.TryDecode(
                token,
                out var decodedSortBy,
                out var decodedDesc,
                out var decodedLast,
                out var decodedLastId);

            ok.Should().BeTrue();
            decodedSortBy.Should().Be(sortBy);
            decodedDesc.Should().Be(desc);
            decodedLast.Should().Be(lastValue);
            decodedLastId.Should().Be(lastId);
        }

        [Fact]
        public void TryDecode_Should_ReturnFalse_For_Invalid_Base64()
        {
            var ok = SearchAfterTokenCodec.TryDecode(
                "invalid_token",
                out _,
                out _,
                out _,
                out _);

            ok.Should().BeFalse();
        }

        [Fact]
        public void TryDecode_Should_ReturnFalse_When_LastCmcId_Is_Invalid()
        {
            var badToken = SearchAfterTokenCodec.Encode(
                TokenSortBy.Name,
                false,
                "ABC",
                0);

            var ok = SearchAfterTokenCodec.TryDecode(
                badToken,
                out _,
                out _,
                out _,
                out _);

            ok.Should().BeFalse();
        }

        [Fact]
        public void TryDecode_Should_ReturnFalse_For_Garbage_Json()
        {
            var garbageJson = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("{\"bad\":1}"));
            var base64Url = garbageJson.TrimEnd('=').Replace('+', '-').Replace('/', '_');

            var ok = SearchAfterTokenCodec.TryDecode(
                base64Url,
                out _,
                out _,
                out _,
                out _);

            ok.Should().BeFalse();
        }
    }
}

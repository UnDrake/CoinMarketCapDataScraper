using CoinMarketCapScraper.Application.Contracts.Query;

namespace CoinMarketCapScraper.Application.Contracts.Token
{
    // Paginated response returned by the token listing endpoint.
    public sealed class TokenListResponseDto
    {
        public int Total { get; set; }
        public int Offset { get; set; }
        public int Limit { get; set; }

        public TokenSortBy? SortBy { get; set; }
        public bool Descending { get; set; }

        public string? Search { get; set; }

        public List<TokenViewDto> Items { get; set; } = new();

        public string? NextSearchAfterToken { get; set; }
    }
}
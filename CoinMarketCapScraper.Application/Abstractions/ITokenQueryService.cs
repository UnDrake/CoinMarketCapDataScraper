using CoinMarketCapScraper.Application.Contracts.Query;
using CoinMarketCapScraper.Application.Contracts.Token;

namespace CoinMarketCapScraper.Application.Abstractions
{
    // Provides DB-backed paging/filtering/sorting for tokens (API read model).
    public interface ITokenQueryService
    {
        // Returns paged token list from DB with search/filter/sort applied.
        Task<TokenListResponseDto> GetOffsetAsync(
            TokenQueryParameters p,
            CancellationToken ct = default);

        Task<TokenListResponseDto> GetCursorAsync(
            TokenCursorQueryParameters p,
            CancellationToken ct = default);
    }
}

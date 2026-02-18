using CoinMarketCapScraper.Application.Contracts.Token;

namespace CoinMarketCapScraper.Application.Abstractions
{
    // Provides token list fetching via CMC JSON listing API.
    public interface ICoinMarketCapJsonScraper
    {
        // Fetches tokens from CMC JSON endpoints in batches.
        Task<IReadOnlyList<TokenDto>> GetAllTokensAsync(CancellationToken ct = default);
    }
}

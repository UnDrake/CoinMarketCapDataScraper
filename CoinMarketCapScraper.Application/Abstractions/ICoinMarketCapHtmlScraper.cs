using CoinMarketCapScraper.Application.Contracts.Token;

namespace CoinMarketCapScraper.Application.Abstractions
{
    // Provides token list scraping via HTML (Playwright / DOM).
    public interface ICoinMarketCapHtmlScraper
    {
        // Scrapes all available tokens from CMC HTML listing.
        Task<IReadOnlyList<TokenDto>> GetAllTokensAsync(CancellationToken ct = default);
    }
}

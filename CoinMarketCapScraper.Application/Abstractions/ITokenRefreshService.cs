namespace CoinMarketCapScraper.Application.Abstractions
{
    // Refreshes DB state by scraping/fetching tokens and upserting them.
    public interface ITokenRefreshService
    {
        // Refreshes tokens using HTML scraper and upserts into DB.
        Task RefreshFromHtmlAsync(CancellationToken ct = default);

        // Refreshes tokens using JSON scraper and upserts into DB.
        Task RefreshFromJsonAsync(CancellationToken ct = default);
    }
}

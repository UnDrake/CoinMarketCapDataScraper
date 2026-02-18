using static CoinMarketCapScraper.Infrastructure.Scraping.CoinMarketCap.CoinMarketCapScraperSettings.JsonApi;

namespace CoinMarketCapScraper.Infrastructure.Scraping.CoinMarketCap
{
    public static class CoinMarketCapListingUrlBuilder
    {
        // Builds CoinMarketCap JSON listing URL with paging parameters (start/limit).
        public static string BuildListingUrl(int start, int limit)
        {
            // Guard against invalid input (keep it safe even if caller passes garbage).
            start = Math.Max(1, start);
            limit = Math.Max(1, limit);

            var baseUri = new Uri(ApiBaseUrl, UriKind.Absolute);

            // Ensure path is absolute for Uri constructor.
            var path = DefaultListingPath.StartsWith('/')
                ? DefaultListingPath
                : "/" + DefaultListingPath;

            var uri = new Uri(baseUri, path);

            // Simple query concat is enough here (values are ints).
            return $"{uri}?start={start}&limit={limit}";
        }
    }
}

namespace CoinMarketCapScraper.Infrastructure.Scraping.CoinMarketCap
{
    public static class CoinMarketCapScraperSettings
    {
        // Common constants shared by HTML + JSON scrapers.
        public static class Common
        {
            public const string UserAgent =
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0 Safari/537.36";
        }

        // HTML / DOM parsing + Playwright selectors.
        public static class Html
        {
            // Main listing page (all tokens view).
            public const string PageUrl = "https://coinmarketcap.com/all/views/all/";

            // XPath used by HtmlAgilityPack parser (static HTML parsing).
            public const string TableRowsXPath =
                "//div[contains(@class,'cmc-table__table-wrapper-outer')]//table//tbody//tr";

            // XPath selectors for name/symbol inside a row (HtmlAgilityPack).
            public const string NameXPath = ".//a[contains(@class,'cmc-table__column-name--name')]";
            public const string SymbolXPath = ".//a[contains(@class,'cmc-table__column-name--symbol')]";
            public const string MarketCapFullXPath = ".//span[@data-nosnippet='true']";

            // CSS selectors used by Playwright runtime DOM.
            public const string TableRows = "table tbody tr";
            public const string LoadMoreButton = "button:has-text(\"Load More\")";
        }

        // JSON API scraping (data-api listing endpoint).
        public static class JsonApi
        {
            // Base host for the public listing API.
            public const string ApiBaseUrl = "https://api.coinmarketcap.com";

            // Listing path (keep leading slash).
            public const string DefaultListingPath = "/data-api/v3/cryptocurrency/listing";

            // HttpClient name registered in DI.
            public const string HttpClientName = "cmc";

            // Default pagination settings for API pulls.
            public const int DefaultBatchSize = 5000;
            public const int DefaultMaxTokens = 20000;

            // Hard safety limits (do not request insane pages).
            public const int MinBatchSize = 100;
            public const int MaxBatchSize = 10_000;
        }

        // Timeouts for Playwright waits/clicks (milliseconds).
        public static class Timeouts
        {
            public const int GotoTimeoutMs = 120_000; 
            public const int WaitTableTimeoutMs = 120_000;
            public const int WaitFirstReadyRowTimeoutMs = 30_000; 
            public const int WaitReadyAfterScrollTimeoutMs = 12_000; 
            public const int WaitProgressAfterClickTimeoutMs = 60_000; 
            public const int ClickTimeoutMs = 30_000; 
        }

        // Scrolling strategy for Playwright (when a scroll container exists or window scroll).
        public static class Scroll
        {
            public const int StepPx = 700; 
            public const int MaxIterations = 10_000; 
            public const int StuckLimit = 20;
            public const int BufferFromBottomPx = 1000;
        }

        // Outer loop limiting (load-more rounds).
        public static class Rounds
        {
            public const int MaxRounds = 200;
            public const int MaxNoProgressRounds = 2; 
        }

        // Polling intervals for WaitForFunction (milliseconds).
        public static class Polling
        {
            public const int FastMs = 100; 
            public const int ProgressMs = 200; 
        }

        // Playwright browser configuration.
        public static class Browser
        {
            // Headless=false is useful for debugging; for CI/production usually true.
            public const bool Headless = true;

            public const int ViewportWidth = 1280;
            public const int ViewportHeight = 900;

            public const string Locale = "en-US";

            // Common Chromium args to reduce detection + stabilize container runs.
            public static readonly string[] ChromiumArgs =
            [
                "--disable-blink-features=AutomationControlled",
                "--no-sandbox",
                "--disable-dev-shm-usage"
            ];
        }
    }
}
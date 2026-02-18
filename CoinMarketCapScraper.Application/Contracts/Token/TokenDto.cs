namespace CoinMarketCapScraper.Application.Contracts.Token
{
    // Internal DTO used between scrapers and persistence layer (raw numeric data, no formatting).
    public sealed class TokenDto
    {
        public long CmcId { get; set; }

        public string Name { get; set; } = null!;
        public string Symbol { get; set; } = null!;

        public decimal PriceUsd { get; set; }
        public decimal MarketCapUsd { get; set; }
        public decimal Volume24hUsd { get; set; }
        public decimal Change24hPercent { get; set; }
    }
}

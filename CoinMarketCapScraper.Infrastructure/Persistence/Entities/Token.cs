namespace CoinMarketCapScraper.Infrastructure.Persistence.Entities
{
    // Represents a cryptocurrency token stored in the local database.
    public class Token
    {
        public long Id { get; set; }
        public long CmcId { get; set; }

        public string Name { get; set; } = null!;
        public string Symbol { get; set; } = null!;

        public decimal PriceUsd { get; set; }
        public decimal MarketCapUsd { get; set; }
        public decimal Volume24hUsd { get; set; }
        public decimal Change24hPercent { get; set; }

        public DateTime UpdatedAtUtc { get; set; }
    }
}

namespace CoinMarketCapScraper.Application.Contracts.Token
{
    // DTO returned to clients.
    public sealed class TokenViewDto
    {
        public string Name { get; set; } = null!;
        public string Symbol { get; set; } = null!;

        public string Price { get; set; } = null!;
        public string MarketCap { get; set; } = null!;
        public string Volume24h { get; set; } = null!;
        public string Change24h { get; set; } = null!;
    }
}

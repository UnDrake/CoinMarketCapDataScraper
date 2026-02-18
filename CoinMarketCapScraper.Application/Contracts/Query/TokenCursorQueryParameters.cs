namespace CoinMarketCapScraper.Application.Contracts.Query
{
    public class TokenCursorQueryParameters : TokenQueryParametersBase
    {
        public string? SearchAfterToken { get; set; }
    }
}

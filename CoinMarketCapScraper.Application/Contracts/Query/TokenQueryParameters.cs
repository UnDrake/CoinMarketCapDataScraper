using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace CoinMarketCapScraper.Application.Contracts.Query
{
    // Query parameters for paginated/filterable token listing endpoint.
    public sealed class TokenQueryParameters : TokenQueryParametersBase
    {
        [DefaultValue(0)]
        [Range(0, int.MaxValue)]
        public int Offset { get; set; } = 0;
    }
}

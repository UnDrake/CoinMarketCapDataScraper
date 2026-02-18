using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace CoinMarketCapScraper.Application.Contracts.Query
{
    // Fields available for sorting token queries.
    public enum TokenSortBy
    {
        UpdatedAtUtc,
        Name,
        Symbol,
        PriceUsd,
        MarketCapUsd,
        Volume24hUsd,
        Change24hPercent
    }

    // Query parameters for paginated/filterable token listing endpoint.
    public class TokenQueryParametersBase
    {
        [DefaultValue(100)]
        [Range(1, 1000)]
        public int Limit { get; set; } = 100;

        public TokenSortBy? SortBy { get; set; }
        public bool Descending { get; set; }

        public string? Search { get; set; }
        public string? Name { get; set; }
        public string? Symbol { get; set; }

        [Range(0, double.MaxValue)] public decimal? MinPriceUsd { get; set; }
        [Range(0, double.MaxValue)] public decimal? MaxPriceUsd { get; set; }

        [Range(0, double.MaxValue)] public decimal? MinMarketCapUsd { get; set; }
        [Range(0, double.MaxValue)] public decimal? MaxMarketCapUsd { get; set; }

        [Range(0, double.MaxValue)] public decimal? MinVolume24hUsd { get; set; }
        [Range(0, double.MaxValue)] public decimal? MaxVolume24hUsd { get; set; }

        [Range(0, double.MaxValue)] public decimal? MinChange24hPercent { get; set; }
        [Range(0, double.MaxValue)] public decimal? MaxChange24hPercent { get; set; }

        public DateTimeOffset? UpdatedFromUtc { get; set; }
        public DateTimeOffset? UpdatedToUtc { get; set; }
    }
}

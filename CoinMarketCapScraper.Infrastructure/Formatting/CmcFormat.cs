using System.Globalization;

namespace CoinMarketCapScraper.Infrastructure.Formatting
{
    // Formats numeric token values (USD / percent) for API/UI output.
    public static class CmcFormat
    {
        private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");

        // Formats large USD value with grouping.
        public static string UsdInt(decimal value)
        {
            if (value == 0)
                return "$0";

            return "$" + value.ToString("#,0.################", Us);
        }

        // Alias for USD formatting used for 24h volume.
        public static string Volume(decimal value)
            => UsdInt(value);

        // Formats price with fractional precision preserved.
        public static string Price(decimal value)
        {
            if (value == 0)
                return "$0";

            return "$" + value.ToString("0.################", Us);
        }

        // Formats percent change.
        public static string Percent(decimal value)
        {
            if (value == 0)
                return "0%";

            return value.ToString("0.################", Us) + "%";
        }
    }
}
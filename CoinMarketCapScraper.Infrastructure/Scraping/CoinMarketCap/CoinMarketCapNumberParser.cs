using System.Globalization;
using System.Text.RegularExpressions;

namespace CoinMarketCapScraper.Infrastructure.Scraping.CoinMarketCap
{
    public static class CoinMarketCapNumberParser
    {
        private static readonly Regex Ws = new(@"\s+", RegexOptions.Compiled); // collapses multiple whitespace
        private static readonly Regex NonNumeric = new(@"[^\d\.\-]", RegexOptions.Compiled);  // fallback cleaner for weird chars

        private const NumberStyles UsdStyles =
            NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign;

        // Normalizes text coming from DOM/HTML (nbsp, extra spaces, newlines).
        public static string Normalize(string s)
        {
            if (string.IsNullOrWhiteSpace(s))
                return string.Empty;

            s = s.Replace('\u00A0', ' '); // non-breaking space
            s = s.Replace("&nbsp;", " ", StringComparison.OrdinalIgnoreCase); // html encoded nbsp
            s = Ws.Replace(s, " "); // collapse whitespace
            return s.Trim();
        }

        // Parses raw into decimal USD value.
        public static decimal ParseUsd(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return 0m;

            // normalize + strip currency markers/spaces
            var s = Normalize(raw)
                .Replace("US$", "", StringComparison.OrdinalIgnoreCase) // sometimes appears on sites
                .Replace("$", "", StringComparison.Ordinal)
                .Replace(" ", "", StringComparison.Ordinal);

            if (s.Length == 0)
                return 0m;

            // extract suffix multipliers
            var (mult, val) = ExtractSuffix(s);

            // remove thousands separators (US style)
            val = val.Replace(",", "", StringComparison.Ordinal);

            // first try: direct decimal parse
            if (!decimal.TryParse(val, UsdStyles, CultureInfo.InvariantCulture, out var v))
            {
                // fallback: strip any non-numeric characters and retry
                var fallback = NonNumeric.Replace(val, "");
                decimal.TryParse(fallback, UsdStyles, CultureInfo.InvariantCulture, out v);
            }

            return v * mult;
        }

        // Parses raw into decimal percent value.
        public static decimal ParsePercent(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return 0m;

            var s = Normalize(raw).Replace("%", "", StringComparison.Ordinal).Trim();

            // handle "<0.01" pattern
            if (s.StartsWith("<", StringComparison.Ordinal))
                s = s.TrimStart('<').Trim();

            // support comma decimals ("0,12") by converting to dot
            s = s.Replace(",", ".", StringComparison.Ordinal);

            return decimal.TryParse(
                s,
                NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out var v)
                ? v
                : 0m;
        }

        // Extracts suffix multiplier
        private static (decimal mult, string value) ExtractSuffix(string s)
        {
            if (string.IsNullOrEmpty(s))
                return (1m, s);

            var last = s[^1];

            return last switch
            {
                'T' or 't' => (1_000_000_000_000m, s[..^1]),
                'B' or 'b' => (1_000_000_000m, s[..^1]),
                'M' or 'm' => (1_000_000m, s[..^1]),
                'K' or 'k' => (1_000m, s[..^1]),
                _ => (1m, s)
            };
        }
    }
}

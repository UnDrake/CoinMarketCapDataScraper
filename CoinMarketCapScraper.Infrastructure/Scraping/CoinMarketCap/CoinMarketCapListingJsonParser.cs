using CoinMarketCapScraper.Application.Contracts.Token;
using System.Globalization;
using System.Text.Json;

namespace CoinMarketCapScraper.Infrastructure.Scraping.CoinMarketCap
{
    public static class CoinMarketCapListingJsonParser
    {
        // Parses CMC listing JSON stream into TokenDto list.
        public static async Task<List<TokenDto>> ParseListingAsync(Stream jsonStream, CancellationToken ct)
        {
            // Parse JSON as document.
            using var doc = await JsonDocument.ParseAsync(jsonStream, cancellationToken: ct);

            // Navigate to data.cryptoCurrencyList (array) or return empty list.
            if (!TryGetCryptoCurrencyList(doc.RootElement, out var list))
                return new List<TokenDto>(0);

            var tokens = new List<TokenDto>(list.GetArrayLength());

            foreach (var item in list.EnumerateArray())
            {
                // CMC id.
                var cmcId = GetLong(item, "id") ?? 0;
                if (cmcId <= 0) continue;

                // Basic identity fields.
                var name = GetString(item, "name") ?? "";
                var symbol = GetString(item, "symbol") ?? "";
                if (string.IsNullOrWhiteSpace(symbol) || string.IsNullOrWhiteSpace(name))
                    continue;

                // Quote fields are optional; default to 0 when missing.
                decimal price = 0m, marketCap = 0m, volume24h = 0m, change24h = 0m;

                if (TryGetFirstQuote(item, out var q))
                {
                    // Keys here match CMC data-api payload.
                    price = GetDecimal(q, "price") ?? 0m;
                    marketCap = GetDecimal(q, "marketCap") ?? 0m;
                    volume24h = GetDecimal(q, "volume24h") ?? 0m;
                    change24h = GetDecimal(q, "percentChange24h") ?? 0m;
                }

                tokens.Add(new TokenDto
                {
                    CmcId = cmcId,
                    Name = name,
                    Symbol = symbol,
                    PriceUsd = price,
                    MarketCapUsd = marketCap,
                    Volume24hUsd = volume24h,
                    Change24hPercent = change24h
                });
            }

            return tokens;
        }

        // Reads long property from JSON object (supports number or numeric string).
        private static long? GetLong(JsonElement obj, string prop)
        {
            if (obj.ValueKind != JsonValueKind.Object || !obj.TryGetProperty(prop, out var v))
                return null;

            try
            {
                return v.ValueKind switch
                {
                    JsonValueKind.Number => v.TryGetInt64(out var n) ? n : null,
                    JsonValueKind.String => long.TryParse(v.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var l) ? l : null,
                    _ => null
                };
            }
            catch
            {
                return null;
            }
        }

        // Locates array in the root JSON payload.
        private static bool TryGetCryptoCurrencyList(JsonElement root, out JsonElement list)
        {
            list = default;

            if (root.ValueKind != JsonValueKind.Object)
                return false;

            if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object)
                return false;

            if (!data.TryGetProperty("cryptoCurrencyList", out list) || list.ValueKind != JsonValueKind.Array)
                return false;

            return true;
        }

        // Gets the first quote object from "quotes" array (if present).
        private static bool TryGetFirstQuote(JsonElement token, out JsonElement quote)
        {
            quote = default;

            if (token.ValueKind != JsonValueKind.Object)
                return false;

            if (!token.TryGetProperty("quotes", out var quotes) || quotes.ValueKind != JsonValueKind.Array)
                return false;

            var en = quotes.EnumerateArray();
            if (!en.MoveNext())
                return false;

            quote = en.Current;
            return quote.ValueKind == JsonValueKind.Object;
        }

        // Reads string property from JSON object (string or other primitive -> ToString     
        private static string? GetString(JsonElement obj, string prop)
        {
            if (obj.ValueKind != JsonValueKind.Object || !obj.TryGetProperty(prop, out var v))
                return null;

            try
            {
                return v.ValueKind switch
                {
                    JsonValueKind.String => v.GetString(),
                    JsonValueKind.Number => v.ToString(),
                    JsonValueKind.True => "true",
                    JsonValueKind.False => "false",
                    _ => v.ToString()
                };
            }
            catch
            {
                return null;
            }
        }

        // Reads decimal property from JSON object (supports number or numeric string).
        private static decimal? GetDecimal(JsonElement obj, string prop)
        {
            if (obj.ValueKind != JsonValueKind.Object || !obj.TryGetProperty(prop, out var v))
                return null;

            try
            {
                return v.ValueKind switch
                {
                    JsonValueKind.Number => v.GetDecimal(),
                    JsonValueKind.String => decimal.TryParse(v.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : null,
                    _ => null
                };
            }
            catch
            {
                return null;
            }
        }
    }
}
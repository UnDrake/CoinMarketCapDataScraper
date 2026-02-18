using CoinMarketCapScraper.Application.Contracts.Query;
using System.Text;
using System.Text.Json;

namespace CoinMarketCapScraper.Infrastructure.Paging
{
    public static class SearchAfterTokenCodec
    {
        private sealed record Cursor(TokenSortBy SortBy, bool Desc, string Last, long LastCmcId);

        public static string Encode(TokenSortBy sortBy, bool desc, string lastValue, long lastCmcId)
        {
            var json = JsonSerializer.Serialize(new Cursor(sortBy, desc, lastValue, lastCmcId));
            return Base64UrlEncode(Encoding.UTF8.GetBytes(json));
        }

        public static bool TryDecode(string token, out TokenSortBy sortBy, out bool desc, out string last, out long lastCmcId)
        {
            sortBy = default;
            desc = default;
            last = "";
            lastCmcId = 0;

            try
            {
                var jsonBytes = Base64UrlDecode(token);
                var cur = JsonSerializer.Deserialize<Cursor>(jsonBytes);

                if (cur is null) return false;
                if (cur.LastCmcId <= 0) return false;

                sortBy = cur.SortBy;
                desc = cur.Desc;
                last = cur.Last ?? "";
                lastCmcId = cur.LastCmcId;

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string Base64UrlEncode(byte[] bytes)
            => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static byte[] Base64UrlDecode(string s)
        {
            s = s.Replace('-', '+').Replace('_', '/');
            switch (s.Length % 4)
            {
                case 2: s += "=="; break;
                case 3: s += "="; break;
            }
            return Convert.FromBase64String(s);
        }
    }
}

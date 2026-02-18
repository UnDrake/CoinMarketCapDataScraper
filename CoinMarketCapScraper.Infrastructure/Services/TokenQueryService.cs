using CoinMarketCapScraper.Application.Abstractions;
using CoinMarketCapScraper.Application.Contracts;
using CoinMarketCapScraper.Application.Contracts.Query;
using CoinMarketCapScraper.Application.Contracts.Token;
using CoinMarketCapScraper.Infrastructure.Formatting;
using CoinMarketCapScraper.Infrastructure.Paging;
using CoinMarketCapScraper.Infrastructure.Persistence;
using CoinMarketCapScraper.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Globalization;

namespace CoinMarketCapScraper.Infrastructure.Services
{
    public sealed class TokenQueryService : ITokenQueryService
    {
        private readonly AppDbContext _db;
        private readonly ILogger<TokenQueryService> _log;

        public TokenQueryService(AppDbContext db, ILogger<TokenQueryService> log)
        {
            _db = db;
            _log = log;
        }

        // Returns paged token list from DB with search/filter/sort applied.
        public async Task<TokenListResponseDto> GetOffsetAsync(TokenQueryParameters p, CancellationToken ct = default)
        {
            Stopwatch? sw = _log.IsEnabled(LogLevel.Debug) ? Stopwatch.StartNew() : null;

            p.Offset = Math.Max(0, p.Offset); // normalize paging
            p.Limit = Math.Clamp(p.Limit, 1, 1000); // protect DB from huge pages

            // Effective sort (default if not provided)
            var sortBy = p.SortBy ?? TokenSortBy.UpdatedAtUtc;
            var desc = p.Descending;

            IQueryable<Token> query = _db.Tokens.AsNoTracking(); // read-only query, faster & less memory

            query = ApplySearch(query, p.Search);   // apply search (name/symbol)
            query = ApplyFilters(query, p);         // apply field filters

            var total = await query.CountAsync(ct); // total after filters/search

            query = ApplySort(query, sortBy, desc); // deterministic ordering for paging

            // Fetch entities first (needed to generate next cursor)
            var page = await query
                .Skip(p.Offset)
                .Take(p.Limit)
                .ToListAsync(ct);

            var items = Map(page);

            sw?.Stop();

            if (_log.IsEnabled(LogLevel.Debug))
            {
                _log.LogDebug(
                    "Tokens (OFFSET): offset={Offset} limit={Limit} sortBy={SortBy} desc={Desc} search={SearchPresent} total={Total} returned={Returned} in {ElapsedMs} ms",
                    p.Offset, p.Limit, sortBy, desc,
                    !string.IsNullOrWhiteSpace(p.Search),
                    total, items.Count, sw?.ElapsedMilliseconds ?? 0);
            }

            return new TokenListResponseDto
            {
                Total = total,
                Offset = p.Offset,
                Limit = p.Limit,
                SortBy = sortBy,
                Descending = desc,
                Search = p.Search,
                Items = items,
                NextSearchAfterToken = null // offset paging does not return cursor
            };
        }

        public async Task<TokenListResponseDto> GetCursorAsync(
            TokenCursorQueryParameters p,
            CancellationToken ct = default)
        {
            Stopwatch? sw = _log.IsEnabled(LogLevel.Debug) ? Stopwatch.StartNew() : null;

            p.Limit = Math.Clamp(p.Limit, 1, 1000); // protect DB from huge pages

            // Effective sort (default if not provided)
            var sortBy = p.SortBy ?? TokenSortBy.UpdatedAtUtc;
            var desc = p.Descending;

            // Decode cursor token if present
            TokenSortBy cursorSortBy = default;
            bool cursorDesc = default;
            string cursorLast = "";
            long cursorLastId = 0;

            var useCursor = !string.IsNullOrWhiteSpace(p.SearchAfterToken);

            if (useCursor)
            {
                // Decode cursor token
                if (!SearchAfterTokenCodec.TryDecode(
                        p.SearchAfterToken!,
                        out cursorSortBy,
                        out cursorDesc,
                        out cursorLast,
                        out cursorLastId))
                    throw new ArgumentException("Invalid search_after_token.");

                // Cursor dictates ordering (must match request)
                // Cursor must match sort order to guarantee stable pagination.
                if (p.SortBy is not null && p.SortBy.Value != cursorSortBy)
                    throw new ArgumentException("search_after_token sortBy mismatch.");

                if (p.Descending != cursorDesc && (p.SortBy is not null || p.Descending))
                    throw new ArgumentException("search_after_token descending mismatch.");

                sortBy = cursorSortBy;
                desc = cursorDesc;
            }

            IQueryable<Token> query = _db.Tokens.AsNoTracking(); // read-only query, faster & less memory

            query = ApplySearch(query, p.Search);   // apply search (name/symbol)
            query = ApplyFilters(query, p);         // apply field filters

            if (useCursor)
                query = ApplySearchAfter(query, sortBy, desc, cursorLast, cursorLastId);

            var total = await query.CountAsync(ct); // total after filters/search

            query = ApplySort(query, sortBy, desc); // deterministic ordering for paging

            // Cursor paging uses Take only (no Skip)
            var page = await query
                .Take(p.Limit)
                .ToListAsync(ct);

            var items = Map(page);

            // Generate next cursor token (continuation)
            // Encodes last entity sort value + CmcId as continuation cursor
            string? next = BuildNextCursor(page, sortBy, desc);

            sw?.Stop();

            if (_log.IsEnabled(LogLevel.Debug))
            {
                _log.LogDebug(
                    "Tokens (CURSOR): limit={Limit} sortBy={SortBy} desc={Desc} cursor={Cursor} search={SearchPresent} total={Total} returned={Returned} in {ElapsedMs} ms",
                    p.Limit, sortBy, desc,
                    useCursor,
                    !string.IsNullOrWhiteSpace(p.Search),
                    total, items.Count, sw?.ElapsedMilliseconds ?? 0);
            }

            return new TokenListResponseDto
            {
                Total = total,
                Offset = 0, // cursor paging does not use offset
                Limit = p.Limit,
                SortBy = sortBy,
                Descending = desc,
                Search = p.Search,
                Items = items,
                NextSearchAfterToken = next
            };
        }

        private static IQueryable<Token> ApplySearch(IQueryable<Token> q, string? search)
        {
            if (string.IsNullOrWhiteSpace(search))
                return q;

            var s = search.Trim();
            return q.Where(t =>
                EF.Functions.Like(t.Name, $"%{s}%") ||
                EF.Functions.Like(t.Symbol, $"%{s}%"));
        }

        // Applies optional filter parameters (ranges + partial string matches) to the query.
        private static IQueryable<Token> ApplyFilters(IQueryable<Token> q, TokenQueryParametersBase p)
        {
            if (!string.IsNullOrWhiteSpace(p.Name))
            {
                var v = p.Name.Trim();
                q = q.Where(t => EF.Functions.Like(t.Name, $"%{v}%")); // partial match
            }

            if (!string.IsNullOrWhiteSpace(p.Symbol))
            {
                var v = p.Symbol.Trim();
                q = q.Where(t => EF.Functions.Like(t.Symbol, $"%{v}%")); // partial match
            }

            if (p.MinPriceUsd is not null) q = q.Where(t => t.PriceUsd >= p.MinPriceUsd.Value);
            if (p.MaxPriceUsd is not null) q = q.Where(t => t.PriceUsd <= p.MaxPriceUsd.Value);

            if (p.MinMarketCapUsd is not null) q = q.Where(t => t.MarketCapUsd >= p.MinMarketCapUsd.Value);
            if (p.MaxMarketCapUsd is not null) q = q.Where(t => t.MarketCapUsd <= p.MaxMarketCapUsd.Value);

            if (p.MinVolume24hUsd is not null) q = q.Where(t => t.Volume24hUsd >= p.MinVolume24hUsd.Value);
            if (p.MaxVolume24hUsd is not null) q = q.Where(t => t.Volume24hUsd <= p.MaxVolume24hUsd.Value);

            if (p.MinChange24hPercent is not null) q = q.Where(t => t.Change24hPercent >= p.MinChange24hPercent.Value);
            if (p.MaxChange24hPercent is not null) q = q.Where(t => t.Change24hPercent <= p.MaxChange24hPercent.Value);

            if (p.UpdatedFromUtc is not null)
                q = q.Where(t => t.UpdatedAtUtc >= p.UpdatedFromUtc.Value.UtcDateTime); // UTC range

            if (p.UpdatedToUtc is not null)
                q = q.Where(t => t.UpdatedAtUtc <= p.UpdatedToUtc.Value.UtcDateTime);   // UTC range

            return q;
        }

        // Applies sorting by any supported field and adds a stable tie-breaker for paging.
        private static IQueryable<Token> ApplySort(IQueryable<Token> q, TokenSortBy sortBy, bool desc)
        {
            IOrderedQueryable<Token> ordered = sortBy switch
            {
                TokenSortBy.UpdatedAtUtc => desc ? q.OrderByDescending(t => t.UpdatedAtUtc) : q.OrderBy(t => t.UpdatedAtUtc),
                TokenSortBy.Name => desc ? q.OrderByDescending(t => t.Name) : q.OrderBy(t => t.Name),
                TokenSortBy.Symbol => desc ? q.OrderByDescending(t => t.Symbol) : q.OrderBy(t => t.Symbol),
                TokenSortBy.PriceUsd => desc ? q.OrderByDescending(t => t.PriceUsd) : q.OrderBy(t => t.PriceUsd),
                TokenSortBy.MarketCapUsd => desc ? q.OrderByDescending(t => t.MarketCapUsd) : q.OrderBy(t => t.MarketCapUsd),
                TokenSortBy.Volume24hUsd => desc ? q.OrderByDescending(t => t.Volume24hUsd) : q.OrderBy(t => t.Volume24hUsd),
                TokenSortBy.Change24hPercent => desc ? q.OrderByDescending(t => t.Change24hPercent) : q.OrderBy(t => t.Change24hPercent),
                _ => desc ? q.OrderByDescending(t => t.UpdatedAtUtc) : q.OrderBy(t => t.UpdatedAtUtc),
            };

            return ordered.ThenBy(t => t.CmcId); // stable tie-breaker
        }

        // Applies search_after_token continuation filter
        // Ensures stable pagination based on sort field + CmcId tie-breaker
        private static IQueryable<Token> ApplySearchAfter(
            IQueryable<Token> q,
            TokenSortBy sortBy,
            bool desc,
            string last,
            long lastCmcId)
        {
            return sortBy switch
            {
                TokenSortBy.UpdatedAtUtc => ApplyAfterDateTime(q, desc,
                    DateTime.Parse(last, null, DateTimeStyles.RoundtripKind).ToUniversalTime(),
                    lastCmcId, nameof(Token.UpdatedAtUtc)),

                TokenSortBy.Name => ApplyAfterString(q, desc, last, lastCmcId, nameof(Token.Name)),
                TokenSortBy.Symbol => ApplyAfterString(q, desc, last, lastCmcId, nameof(Token.Symbol)),

                TokenSortBy.PriceUsd => ApplyAfterDecimal(q, desc,
                    decimal.Parse(last, CultureInfo.InvariantCulture),
                    lastCmcId, nameof(Token.PriceUsd)),

                TokenSortBy.MarketCapUsd => ApplyAfterDecimal(q, desc,
                    decimal.Parse(last, CultureInfo.InvariantCulture),
                    lastCmcId, nameof(Token.MarketCapUsd)),

                TokenSortBy.Volume24hUsd => ApplyAfterDecimal(q, desc
                    , decimal.Parse(last, CultureInfo.InvariantCulture),
                    lastCmcId, nameof(Token.Volume24hUsd)),

                TokenSortBy.Change24hPercent => ApplyAfterDecimal(q, desc,
                    decimal.Parse(last, CultureInfo.InvariantCulture),
                    lastCmcId, nameof(Token.Change24hPercent)),

                _ => q
            };
        }

        // Applies search_after_token continuation filter (DateTime field)
        private static IQueryable<Token> ApplyAfterDateTime(
            IQueryable<Token> q,
            bool desc,
            DateTime lastVal,
            long lastCmcId,
            string prop)
        {
            return desc
                ? q.Where(t => EF.Property<DateTime>(t, prop) < lastVal
                            || (EF.Property<DateTime>(t, prop) == lastVal && t.CmcId > lastCmcId))
                : q.Where(t => EF.Property<DateTime>(t, prop) > lastVal
                            || (EF.Property<DateTime>(t, prop) == lastVal && t.CmcId > lastCmcId));
        }

        // Applies search_after_token continuation filter (decimal field)
        private static IQueryable<Token> ApplyAfterDecimal(
            IQueryable<Token> q,
            bool desc,
            decimal lastVal,
            long lastCmcId,
            string prop)
        {
            return desc
                ? q.Where(t => EF.Property<decimal>(t, prop) < lastVal
                            || (EF.Property<decimal>(t, prop) == lastVal && t.CmcId > lastCmcId))
                : q.Where(t => EF.Property<decimal>(t, prop) > lastVal
                            || (EF.Property<decimal>(t, prop) == lastVal && t.CmcId > lastCmcId));
        }

        // Applies search_after_token continuation filter (string field)
        private static IQueryable<Token> ApplyAfterString(
            IQueryable<Token> q,
            bool desc,
            string lastVal,
            long lastCmcId,
            string prop)
        {
            return desc
                ? q.Where(t => string.Compare(EF.Property<string>(t, prop), lastVal) < 0
                            || (EF.Property<string>(t, prop) == lastVal && t.CmcId > lastCmcId))
                : q.Where(t => string.Compare(EF.Property<string>(t, prop), lastVal) > 0
                            || (EF.Property<string>(t, prop) == lastVal && t.CmcId > lastCmcId));
        }

        // Maps entities -> API DTO
        private static List<TokenViewDto> Map(List<Token> page)
            => page.Select(t => new TokenViewDto
            {
                Name = t.Name,
                Symbol = t.Symbol,
                Price = CmcFormat.Price(t.PriceUsd),
                MarketCap = CmcFormat.UsdInt(t.MarketCapUsd),
                Volume24h = CmcFormat.Volume(t.Volume24hUsd),
                Change24h = CmcFormat.Percent(t.Change24hPercent),
            }).ToList();

        // Builds next cursor token from last entity (or null when page is empty)
        private static string? BuildNextCursor(List<Token> page, TokenSortBy sortBy, bool desc)
        {
            if (page.Count == 0)
                return null;

            var lastEntity = page[^1];

            var lastValue = sortBy switch
            {
                TokenSortBy.UpdatedAtUtc => lastEntity.UpdatedAtUtc.ToUniversalTime().ToString("O"),
                TokenSortBy.Name => lastEntity.Name,
                TokenSortBy.Symbol => lastEntity.Symbol,
                TokenSortBy.PriceUsd => lastEntity.PriceUsd.ToString(CultureInfo.InvariantCulture),
                TokenSortBy.MarketCapUsd => lastEntity.MarketCapUsd.ToString(CultureInfo.InvariantCulture),
                TokenSortBy.Volume24hUsd => lastEntity.Volume24hUsd.ToString(CultureInfo.InvariantCulture),
                TokenSortBy.Change24hPercent => lastEntity.Change24hPercent.ToString(CultureInfo.InvariantCulture),
                _ => lastEntity.UpdatedAtUtc.ToUniversalTime().ToString("O"),
            };

            return SearchAfterTokenCodec.Encode(sortBy, desc, lastValue, lastEntity.CmcId);
        }
    }
}
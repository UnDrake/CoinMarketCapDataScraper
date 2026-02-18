using CoinMarketCapScraper.Application.Abstractions;
using CoinMarketCapScraper.Application.Contracts.Token;
using CoinMarketCapScraper.Infrastructure.Scraping.CoinMarketCap;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using static CoinMarketCapScraper.Infrastructure.Scraping.CoinMarketCap.CoinMarketCapScraperSettings;

namespace CoinMarketCapScraper.Infrastructure.Scraping
{
    public sealed class CoinMarketCapJsonScraper : ICoinMarketCapJsonScraper
    {
        private readonly HttpClient _http;
        private readonly ILogger<CoinMarketCapJsonScraper> _log;

        public CoinMarketCapJsonScraper(IHttpClientFactory factory, ILogger<CoinMarketCapJsonScraper> log)
        {
            _http = factory.CreateClient(JsonApi.HttpClientName);
            _log = log;
        }

        // Downloads CoinMarketCap listing JSON in batches and returns up to DefaultMaxTokens parsed TokenDto.
        public async Task<IReadOnlyList<TokenDto>> GetAllTokensAsync(CancellationToken ct)
        {
            var sw = Stopwatch.StartNew(); // measure full scrape time

            var maxTokens = JsonApi.DefaultMaxTokens;
            var limit = Math.Clamp(JsonApi.DefaultBatchSize, JsonApi.MinBatchSize, JsonApi.MaxBatchSize);

            var result = new List<TokenDto>(capacity: maxTokens);

            var start = 1;
            var batchIndex = 0;

            _log.LogInformation("CMC JSON scrape started: maxTokens={MaxTokens} batchSize={BatchSize}.", maxTokens, limit);

            try
            {
                while (result.Count < maxTokens)
                {
                    ct.ThrowIfCancellationRequested();
                    batchIndex++;

                    var url = CoinMarketCapListingUrlBuilder.BuildListingUrl(start, limit);

                    using var req = new HttpRequestMessage(HttpMethod.Get, url);

                    req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                    using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);

                    if (resp.StatusCode == HttpStatusCode.TooManyRequests)
                    {
                        // Caller decides whether to retry; we fail fast to avoid hammering.
                        _log.LogWarning("CMC JSON rate limit (429) on batch={Batch} start={Start} limit={Limit}.", batchIndex, start, limit);
                        throw new HttpRequestException(
                            "CoinMarketCap rate limit (429).",
                            inner: null,
                            statusCode: HttpStatusCode.TooManyRequests);
                    }

                    resp.EnsureSuccessStatusCode();

                    await using var stream = await resp.Content.ReadAsStreamAsync(ct);
                    var batch = await CoinMarketCapListingJsonParser.ParseListingAsync(stream, ct);

                    _log.LogDebug("CMC JSON batch parsed: batch={Batch} start={Start} got={Count}.", batchIndex, start, batch.Count);

                    if (batch.Count == 0)
                        break; // no more data

                    // Respect maxTokens cap.
                    var remaining = maxTokens - result.Count;
                    if (remaining <= 0)
                        break;

                    if (batch.Count > remaining)
                        batch = batch.Take(remaining).ToList();

                    result.AddRange(batch);

                    // If API returned less than requested, we've reached the end.
                    if (batch.Count < limit)
                        break;

                    start += limit; // next page
                }

                // Deduplicate by CmcId (API sometimes repeats).
                var unique = result
                    .Where(x => x is not null && x.CmcId > 0)
                    .GroupBy(x => x.CmcId)
                    .Select(g => g.First())
                    .ToList();

                sw.Stop();

                _log.LogInformation(
                    "CMC JSON scrape finished: total={Total} unique={Unique} batches={Batches} in {ElapsedMs} ms.",
                    result.Count, unique.Count, batchIndex, sw.ElapsedMilliseconds);

                return unique;
            }
            catch (OperationCanceledException)
            {
                sw.Stop();
                _log.LogWarning("CMC JSON scrape canceled after {ElapsedMs} ms (batches={Batches} total={Total}).",
                    sw.ElapsedMilliseconds, batchIndex, result.Count);
                throw;
            }
            catch (Exception ex)
            {
                sw.Stop();
                _log.LogError(ex, "CMC JSON scrape failed after {ElapsedMs} ms (batches={Batches} total={Total}).",
                    sw.ElapsedMilliseconds, batchIndex, result.Count);
                throw;
            }
        }
    }
}

using CoinMarketCapScraper.Application.Abstractions;
using CoinMarketCapScraper.Application.Contracts.Token;
using CoinMarketCapScraper.Infrastructure.Scraping.CoinMarketCap;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;
using System.Diagnostics;
using static CoinMarketCapScraper.Infrastructure.Scraping.CoinMarketCap.CoinMarketCapScraperSettings;

namespace CoinMarketCapScraper.Infrastructure.Scraping
{
    public sealed class CoinMarketCapHtmlScraper : ICoinMarketCapHtmlScraper
    {
        private readonly ILogger<CoinMarketCapHtmlScraper> _log;

        public CoinMarketCapHtmlScraper(ILogger<CoinMarketCapHtmlScraper> log)
        {
            _log = log;
        }

        // Scrapes CoinMarketCap "all" page via Playwright (Load More + scroll) and returns parsed TokenDto list.
        public async Task<IReadOnlyList<TokenDto>> GetAllTokensAsync(CancellationToken ct = default)
        {
            var sw = Stopwatch.StartNew(); // measure full scrape time

            _log.LogInformation("CMC HTML scrape started: url={Url} headless={Headless}.", Html.PageUrl, Browser.Headless);

            var noProgress = 0;

            using var playwright = await Playwright.CreateAsync();

            await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = Browser.Headless,
                Args = Browser.ChromiumArgs
            });

            var context = await browser.NewContextAsync(new BrowserNewContextOptions
            {
                UserAgent = Common.UserAgent,
                ViewportSize = new ViewportSize { Width = Browser.ViewportWidth, Height = Browser.ViewportHeight },
                Locale = Browser.Locale
            });

            // Minimizes traffic: block images/fonts/media/stylesheet and common trackers.
            await context.RouteAsync("**/*", route =>
            {
                var req = route.Request;
                var rt = req.ResourceType;
                var url = req.Url;

                if (rt is "image" or "font" or "media" or "stylesheet")
                    return route.AbortAsync();

                if (url.Contains("doubleclick", StringComparison.OrdinalIgnoreCase) ||
                    url.Contains("googletagmanager", StringComparison.OrdinalIgnoreCase) ||
                    url.Contains("google-analytics", StringComparison.OrdinalIgnoreCase) ||
                    url.Contains("facebook", StringComparison.OrdinalIgnoreCase) ||
                    url.Contains("segment", StringComparison.OrdinalIgnoreCase) ||
                    url.Contains("hotjar", StringComparison.OrdinalIgnoreCase))
                    return route.AbortAsync();

                return route.ContinueAsync();
            });

            var page = await context.NewPageAsync();

            try
            {
                await NavigateAndWaitTableAsync(page);

                var scrollSelector = await DetectScrollContainerSelectorAsync(page);
                _log.LogInformation("Scroll container selector: {Selector}", scrollSelector ?? "(document)");

                var loadMore = page.Locator(Html.LoadMoreButton).First;

                await WaitFirstReadyRowAsync(page);
                _log.LogInformation("First ready rows detected.");

                for (var round = 0; round < Rounds.MaxRounds; round++)
                {
                    ct.ThrowIfCancellationRequested();

                    var before = await GetViewportStateAsync(page, scrollSelector);

                    _log.LogDebug(
                            "Round {Round}: rows={Rows} visible={Visible} ready={Ready} scrollTop={Top} h={H} sh={SH}",
                            round + 1, before.TotalRows, before.VisibleRows, before.VisibleReadyRows,
                            before.ScrollTop, before.ClientHeight, before.ScrollHeight);

                    await ScrollToBorderOnceAsync(page, scrollSelector);

                    if (!await IsClickableAsync(loadMore))
                    {
                        _log.LogInformation("Load More not clickable/visible -> stop at round {Round}.", round + 1);
                        break;
                    }

                    await ClickLoadMoreAsync(loadMore);
                    _log.LogDebug("Load More clicked.");

                    if (!await WaitProgressAfterLoadMoreAsync(page, scrollSelector, before))
                    {
                        noProgress++;

                        _log.LogDebug("No progress after Load More (noProgress={NoProgress}/{Limit}).",
                            noProgress, Rounds.MaxNoProgressRounds);

                        if (noProgress >= Rounds.MaxNoProgressRounds)
                        {
                            _log.LogInformation("Stop due to no progress after Load More (round={Round}).", round + 1);
                            break;
                        }
                    }
                    else
                    {
                        noProgress = 0;
                    }
                }

                var rows = await page.EvaluateAsync<DomTokenRow[]>(CoinMarketCapJs.ExtractTokensFromDom);

                var tokens = rows
                    .Where(x => x.CmcId > 0 && !string.IsNullOrWhiteSpace(x.Symbol) && !string.IsNullOrWhiteSpace(x.Name))
                    .Select(x => new TokenDto
                    {
                        CmcId = x.CmcId,
                        Name = x.Name,
                        Symbol = x.Symbol,
                        PriceUsd = CoinMarketCapNumberParser.ParseUsd(x.PriceText),
                        MarketCapUsd = CoinMarketCapNumberParser.ParseUsd(x.MarketCapText),
                        Volume24hUsd = CoinMarketCapNumberParser.ParseUsd(x.VolumeText),
                        Change24hPercent = CoinMarketCapNumberParser.ParsePercent(x.Change24hText)
                    })
                    .ToList();

                sw.Stop();

                _log.LogInformation("CMC HTML scrape finished: domRows={DomRows} tokens={Tokens} in {ElapsedMs} ms.",
                    rows.Length, tokens.Count, sw.ElapsedMilliseconds);

                return tokens;
            }
            catch (OperationCanceledException)
            {
                sw.Stop();
                _log.LogWarning("CMC HTML scrape canceled after {ElapsedMs} ms.", sw.ElapsedMilliseconds);
                throw;
            }
            catch (Exception ex)
            {
                sw.Stop();
                _log.LogError(ex, "CMC HTML scrape failed after {ElapsedMs} ms.", sw.ElapsedMilliseconds);
                throw;
            }
        }

        // Row DTO returned from JS DOM extractor.
        private sealed record DomTokenRow
        {
            public long CmcId { get; set; }
            public string Name { get; set; } = "";
            public string Symbol { get; set; } = "";

            public string PriceText { get; set; } = "";
            public string MarketCapText { get; set; } = "";
            public string VolumeText { get; set; } = "";
            public string Change24hText { get; set; } = "";
        }

        // Opens listing page and waits for table rows to exist.
        private static async Task NavigateAndWaitTableAsync(IPage page)
        {
            await page.GotoAsync(Html.PageUrl, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = Timeouts.GotoTimeoutMs
            });

            await page.WaitForSelectorAsync(Html.TableRows, new PageWaitForSelectorOptions
            {
                Timeout = Timeouts.WaitTableTimeoutMs
            });
        }

        // Waits until at least one table row has a ready /currencies/ link.
        private static Task WaitFirstReadyRowAsync(IPage page)
            => page.WaitForFunctionAsync(
                CoinMarketCapJs.HasAnyReadyRow,
                new PageWaitForFunctionOptions
                {
                    Timeout = Timeouts.WaitFirstReadyRowTimeoutMs,
                    PollingInterval = Polling.FastMs
                });

        // Checks if "Load More" locator is visible and enabled.
        private static async Task<bool> IsClickableAsync(ILocator locator)
            => await locator.IsVisibleAsync() && await locator.IsEnabledAsync();

        // Clicks "Load More" with scroll-into-view to avoid overlay issues
        private static async Task ClickLoadMoreAsync(ILocator loadMore)
        {
            await loadMore.ScrollIntoViewIfNeededAsync();
            await loadMore.ClickAsync(new LocatorClickOptions { Timeout = Timeouts.ClickTimeoutMs });
        }

        // Snapshot of scroll + viewport + "ready rows" state.
        private sealed record ViewportState(
            int TotalRows,
            int VisibleRows,
            int VisibleReadyRows,
            int VisibleLoadingRows,
            double ScrollTop,
            double ClientHeight,
            double ScrollHeight);

        // Gets current viewport state (rows/ready/scroll) from the page.
        private static async Task<ViewportState> GetViewportStateAsync(IPage page, string? scrollSelector)
        {
            var s = await page.EvaluateAsync<dynamic>(
                CoinMarketCapJs.GetViewportState,
                new { sel = scrollSelector });

            return new ViewportState(
                TotalRows: (int)s.totalRows,
                VisibleRows: (int)s.visibleRows,
                VisibleReadyRows: (int)s.visibleReadyRows,
                VisibleLoadingRows: (int)s.visibleLoadingRows,
                ScrollTop: (double)s.scrollTop,
                ClientHeight: (double)s.clientHeight,
                ScrollHeight: (double)s.scrollHeight
            );
        }

        // Waits until all currently visible rows become "ready" (no skeleton rows
        private static Task WaitVisibleReadyAsync(IPage page, string? scrollSelector, int timeoutMs)
            => page.WaitForFunctionAsync(
                CoinMarketCapJs.AreVisibleRowsReady,
                new { sel = scrollSelector },
                new PageWaitForFunctionOptions
                {
                    Timeout = timeoutMs,
                    PollingInterval = Polling.FastMs
                });

        // Scrolls down in steps until reaching near-bottom of current scroll container.
        private static async Task ScrollToBorderOnceAsync(IPage page, string? scrollSelector)
        {
            double lastTop = -1;
            var stuckRounds = 0;

            for (var i = 0; i < Scroll.MaxIterations && stuckRounds < Scroll.StuckLimit; i++)
            {
                var before = await GetViewportStateAsync(page, scrollSelector);

                if (before.ScrollHeight <= 0 || before.ClientHeight <= 0)
                {
                    await ScrollStepAsync(page, scrollSelector, 300);
                    continue;
                }

                var maxTopAllowed = Math.Max(0.0, before.ScrollHeight - before.ClientHeight - Scroll.BufferFromBottomPx);
                if (before.ScrollTop >= maxTopAllowed - 1.0)
                    break;

                var remaining = maxTopAllowed - before.ScrollTop;
                var dy = (int)Math.Max(1, Math.Min(Scroll.StepPx, remaining));

                await ScrollStepAsync(page, scrollSelector, dy);

                // Wait only for visible rows (avoids waiting for full page render).
                await WaitVisibleReadyAsync(page, scrollSelector, Timeouts.WaitReadyAfterScrollTimeoutMs);

                var after = await GetViewportStateAsync(page, scrollSelector);

                stuckRounds = Math.Abs(after.ScrollTop - lastTop) < 1.0 ? stuckRounds + 1 : 0;
                lastTop = after.ScrollTop;
            }
        }

        // Waits for table growth / scrollHeight growth after clicking "Load More".
        private static async Task<bool> WaitProgressAfterLoadMoreAsync(IPage page, string? scrollSelector, ViewportState before)
        {
            try
            {
                await page.WaitForFunctionAsync(
                    CoinMarketCapJs.HasProgressAfterLoadMore,
                    new { sel = scrollSelector, total = before.TotalRows, height = before.ScrollHeight },
                    new PageWaitForFunctionOptions
                    {
                        Timeout = Timeouts.WaitProgressAfterClickTimeoutMs,
                        PollingInterval = Polling.ProgressMs
                    });

                await WaitVisibleReadyAsync(page, scrollSelector, Timeouts.WaitReadyAfterScrollTimeoutMs);
                return true;
            }
            catch
            {
                return false;
            }
        }

        // Performs a single scroll step (either within detected container or via mouse wheel).
        private static async Task ScrollStepAsync(IPage page, string? scrollSelector, int dy)
        {
            if (dy <= 0) return;

            if (!string.IsNullOrWhiteSpace(scrollSelector))
            {
                await page.EvaluateAsync(
                    CoinMarketCapJs.ScrollStep,
                    new { sel = scrollSelector, dy });
                return;
            }

            await page.Mouse.WheelAsync(0, dy);
        }

        // Detects the nearest scrollable element around the table and returns selector (or null for document).
        private static Task<string?> DetectScrollContainerSelectorAsync(IPage page)
            => page.EvaluateAsync<string?>(CoinMarketCapJs.DetectScrollContainerSelector);
    }
}
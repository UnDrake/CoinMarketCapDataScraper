namespace CoinMarketCapScraper.Infrastructure.Scraping.CoinMarketCap
{
    public static class CoinMarketCapJs
    {
        // True when table has at least one "ready" row (a currency link is present).
        public const string HasAnyReadyRow = """
            () => {
                const rows = Array.from(document.querySelectorAll('table tbody tr'));
                return rows.length > 0 && rows.some(r => r.querySelector('a[href^="/currencies/"]'));
            }
        """;

        // Detects the nearest scrollable container for the table and returns a stable selector for it (or null to use page scroll).
        public const string DetectScrollContainerSelector = """
            () => {
                const table = document.querySelector('table');
                if (!table) return null;

                let el = table.parentElement;
                for (let i = 0; i < 20 && el; i++) {
                    const st = getComputedStyle(el);
                    if ((st.overflowY === 'auto' || st.overflowY === 'scroll') && el.scrollHeight > el.clientHeight + 5) {
                        el.setAttribute('data-scraper-scroll', '1');
                        return '[data-scraper-scroll="1"]';
                    }
                    el = el.parentElement;
                }
                return null;
            }
        """;

        // Returns current viewport/scroll stats and how many visible rows are "ready" vs "loading".
        public const string GetViewportState = """
            (args) => {
                const sel = args && args.sel ? args.sel : null;
                const scroller = sel ? document.querySelector(sel) : document.scrollingElement;

                const vh = sel ? (scroller ? scroller.clientHeight : window.innerHeight) : window.innerHeight;
                const topOffset = sel ? (scroller ? scroller.getBoundingClientRect().top : 0) : 0;

                const rows = document.querySelectorAll('table tbody tr');
                const total = rows.length;

                let visible = 0, ready = 0;

                for (let i = 0; i < rows.length; i++) {
                    const r = rows[i];
                    const rc = r.getBoundingClientRect();

                    const top = rc.top - topOffset;
                    const bottom = rc.bottom - topOffset;

                    if (bottom < 0) continue;
                    if (top > vh) break;

                    visible++;

                    if (r.querySelector('a[href^="/currencies/"]')) ready++;
                }

                const st = scroller ? (scroller.scrollTop || 0) : 0;
                const ch = scroller ? (scroller.clientHeight || 0) : 0;
                const sh = scroller ? (scroller.scrollHeight || 0) : 0;

                return {
                    totalRows: total,
                    visibleRows: visible,
                    visibleReadyRows: ready,
                    visibleLoadingRows: Math.max(0, visible - ready),
                    scrollTop: st,
                    clientHeight: ch,
                    scrollHeight: sh
                };
            }
        """;

        // True when every visible row in the viewport contains a currency link (used to avoid parsing skeleton rows).
        public const string AreVisibleRowsReady = """
            (args) => {
                const sel = args && args.sel ? args.sel : null;
                const scroller = sel ? document.querySelector(sel) : document.scrollingElement;

                const vh = sel ? (scroller ? scroller.clientHeight : window.innerHeight) : window.innerHeight;
                const topOffset = sel ? (scroller ? scroller.getBoundingClientRect().top : 0) : 0;

                const rows = document.querySelectorAll('table tbody tr');

                for (let i = 0; i < rows.length; i++) {
                    const r = rows[i];
                    const rc = r.getBoundingClientRect();

                    const top = rc.top - topOffset;
                    const bottom = rc.bottom - topOffset;

                    if (bottom < 0) continue;
                    if (top > vh) break;

                    if (!r.querySelector('a[href^="/currencies/"]')) return false;
                }

                return true;
            }
        """;

        // True when Load More click caused progress (more rows, or scrollHeight grew noticeably).
        public const string HasProgressAfterLoadMore = """
            (args) => {
                const sel = args && args.sel ? args.sel : null;
                const scroller = sel ? document.querySelector(sel) : document.scrollingElement;

                const rows = document.querySelectorAll('table tbody tr').length;
                const sh = scroller ? (scroller.scrollHeight || 0) : 0;

                const prevTotal = (args && typeof args.total === 'number') ? args.total : 0;
                const prevHeight = (args && typeof args.height === 'number') ? args.height : 0;

                // Slightly bigger tolerance helps with rounding/virtualized layouts.
                return rows > prevTotal || sh > (prevHeight + 25);
            }
        """;

        // Scrolls either the detected container or the page (safe even if sel is null).
        public const string ScrollStep = """
            (args) => {
                const sel = args && args.sel ? args.sel : null;
                const dy = args && typeof args.dy === 'number' ? args.dy : 0;

                const el = sel ? document.querySelector(sel) : document.scrollingElement;
                if (!el) return;

                const cur = el.scrollTop || 0;
                el.scrollTop = cur + dy;
            }
        """;

        // Extracts tokens from current DOM table rows (best-effort; skips incomplete rows).
        public const string ExtractTokensFromDom = """
            () => {
                const rows = Array.from(document.querySelectorAll('table tbody tr'));

                const tokens = [];
                for (const r of rows) {
                    const tds = r.querySelectorAll('td');
                    if (!tds || tds.length < 9) continue;

                    const nameCell = tds[1];
                    if (!nameCell) continue;

                    const img = nameCell.querySelector('img');
                    let cmcId = 0;

                    // Try parse CMC id from icon src: ".../<id>.png"
                    if (img) {
                        const src = img.getAttribute('src') || '';
                        const m = src.match(/\/(\d+)\.png/i);
                        if (m) cmcId = parseInt(m[1], 10) || 0;

                        // Fallback: parse from css class: "cmc-static-icon-<id>"
                        if (!cmcId) {
                            const cls = img.getAttribute('class') || '';
                            const m2 = cls.match(/cmc-static-icon-(\d+)/i);
                            if (m2) cmcId = parseInt(m2[1], 10) || 0;
                        }
                    }

                    const symbolEl = nameCell.querySelector('a.cmc-table__column-name--symbol');
                    const nameEl = nameCell.querySelector('a.cmc-table__column-name--name');

                    const symbol = (symbolEl ? symbolEl.textContent : (tds[2]?.textContent || '')).trim();
                    const name = (nameEl ? nameEl.textContent : '').trim();

                    if (!cmcId || !symbol || !name) continue;

                    const marketCapFull =
                        tds[3]?.querySelector('[data-nosnippet="true"]')?.textContent ||
                        tds[3]?.textContent || '';

                    const priceText = tds[4]?.textContent || '';
                    const volumeText = tds[6]?.textContent || '';
                    const change24hText = tds[8]?.textContent || '';

                    tokens.push({
                        cmcId,
                        name,
                        symbol,
                        marketCapText: marketCapFull.trim(),
                        priceText: priceText.trim(),
                        volumeText: volumeText.trim(),
                        change24hText: change24hText.trim()
                    });
                }

                return tokens;
            }
        """;
    }
}

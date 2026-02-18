using CoinMarketCapScraper.Application.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace CoinMarketCapScraper.API.Controllers
{
    // Triggers token refresh from external CoinMarketCap sources.
    [ApiController]
    [Route("refresh")]
    public class RefreshController : ControllerBase
    {
        private readonly ITokenRefreshService _refresh;

        public RefreshController(ITokenRefreshService refresh) => _refresh = refresh;

        [HttpPost("html")]
        public async Task<IActionResult> RefreshFromHtml(CancellationToken ct)
        {
            await _refresh.RefreshFromHtmlAsync(ct);
            return Ok(new { status = "ok", source = "html" });
        }

        [HttpPost("json")]
        public async Task<IActionResult> RefreshFromJson(CancellationToken ct)
        {
            await _refresh.RefreshFromJsonAsync(ct);
            return Ok(new { status = "ok", source = "json" });
        }
    }
}

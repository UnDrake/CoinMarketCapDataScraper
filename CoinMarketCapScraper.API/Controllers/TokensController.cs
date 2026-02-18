using CoinMarketCapScraper.Application.Abstractions;
using CoinMarketCapScraper.Application.Contracts.Query;
using Microsoft.AspNetCore.Mvc;

namespace CoinMarketCapScraper.API.Controllers
{
    // Triggers the retrieval of tokens from the database.
    [ApiController]
    [Route("tokens")]
    public class TokensController : ControllerBase
    {
        private readonly ITokenQueryService _svc;

        public TokensController(ITokenQueryService svc) => _svc = svc;

        [HttpGet]
        public async Task<IActionResult> GetOffset([FromQuery] TokenQueryParameters p, CancellationToken ct)
            => Ok(await _svc.GetOffsetAsync(p, ct));

        [HttpGet("cursor")]
        public async Task<IActionResult> GetCursor([FromQuery] TokenCursorQueryParameters p, CancellationToken ct)
            => Ok(await _svc.GetCursorAsync(p, ct));
    }
}
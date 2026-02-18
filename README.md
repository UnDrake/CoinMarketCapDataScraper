# CoinMarketCapScraper

ASP.NET Core Web API that **refreshes cryptocurrency token data** from CoinMarketCap via two sources:

- **HTML scraping** (Playwright, DOM table extraction + "Load More" flow)
- **JSON listing API** (CoinMarketCap data-api endpoint, batch loading)

Data is stored locally in **SQLite** via **EF Core**, and exposed through a paginated query API with:
- filtering + ranges
- sorting
- **offset pagination** and **cursor pagination** (`search_after_token`)

---

## Features

- Refresh tokens into DB:
  - `POST /refresh/html` — Playwright/DOM scrape
  - `POST /refresh/json` — JSON listing API scrape
- Query tokens from DB:
  - `GET /tokens` — offset pagination
  - `GET /tokens/cursor` — cursor pagination (stable ordering, continuation token)
- Centralized exception handling middleware:
  - 400 (bad input)
  - 409 (DB conflict)
  - 429 (rate limited)
  - 502 (upstream error)
  - 504 (timeout)
  - 500 (unexpected)
- Unit + Integration tests (xUnit)

---

## Tech Stack

- .NET 8
- ASP.NET Core Web API
- EF Core + SQLite
- Playwright (HTML scraping)
- xUnit + FluentAssertions

---

## Project Structure (high level)

- `CoinMarketCapScraper.API`
  - Controllers: `RefreshController`, `TokensController`
  - Middleware: `ApiExceptionMiddleware`
  - Startup/DI: `Program.cs`
- `CoinMarketCapScraper.Application`
  - Abstractions: `ICoinMarketCapHtmlScraper`, `ICoinMarketCapJsonScraper`, `ITokenRefreshService`, `ITokenQueryService`
  - Contracts/DTO: `TokenDto`, `TokenViewDto`, `TokenListResponseDto`
  - Query params: `TokenQueryParameters`, `TokenCursorQueryParameters`, `TokenSortBy`
- `CoinMarketCapScraper.Infrastructure`
  - Persistence: `AppDbContext`, entity `Token`
  - Scraping:
    - HTML: `CoinMarketCapHtmlScraper` + `CoinMarketCapJs` + number parsing
    - JSON: `CoinMarketCapJsonScraper` + `CoinMarketCapListingJsonParser` + URL builder
  - Services: `TokenRefreshService`, `TokenQueryService`
  - Paging: `SearchAfterTokenCodec`
  - Formatting: `CmcFormat`
- `CoinMarketCapScraper.UnitTests`
  - Unit tests for parsing/formatting/paging/querying
  - Integration tests for controllers + DB
  - Integration tests for refresh endpoints (scrapers mocked)

---

## Setup & Run

### Prerequisites
- .NET 8 SDK
- (Optional) Playwright browsers (only required for `/refresh/html`)

### Configure DB

SQLite connection is configured in `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "Default": "Data Source=coinmarketcap.db"
  }
}

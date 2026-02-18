using FluentAssertions;
using System.Net;
using System.Text.Json;

namespace CoinMarketCapScraper.UnitTests
{
    public sealed class ValidationProblemDetailsIntegrationTests : IClassFixture<ApiFactory>
    {
        private readonly ApiFactory _factory;

        public ValidationProblemDetailsIntegrationTests(ApiFactory factory) => _factory = factory;

        [Fact]
        public async Task GetTokens_LimitZero_Should_Return_400_ProblemJson_With_Errors()
        {
            var client = _factory.CreateClient();

            var resp = await client.GetAsync("/tokens?offset=0&limit=0");

            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            resp.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");

            var json = await resp.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            doc.RootElement.GetProperty("status").GetInt32().Should().Be(400);

            // ValidationProblemDetails has "errors" object
            var errors = doc.RootElement.GetProperty("errors");

            errors.EnumerateObject().Any(p =>
                p.Name.Contains("Limit", StringComparison.OrdinalIgnoreCase)).Should().BeTrue();
        }
    }
}

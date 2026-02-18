using CoinMarketCapScraper.API.Middleware;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;
using System.Text.Json;

namespace CoinMarketCapScraper.UnitTests
{
    public sealed class ApiExceptionMiddlewareTests
    {
        private static async Task<(int Status, string Body, string ContentType)> InvokeAsync(Exception ex)
        {
            var ctx = new DefaultHttpContext();
            ctx.Request.Method = "GET";
            ctx.Request.Path = "/test";
            ctx.Response.Body = new MemoryStream();

            RequestDelegate next = _ => throw ex;

            var mw = new ApiExceptionMiddleware(next, NullLogger<ApiExceptionMiddleware>.Instance);

            await mw.Invoke(ctx);

            ctx.Response.Body.Position = 0;
            var body = await new StreamReader(ctx.Response.Body).ReadToEndAsync();

            return (ctx.Response.StatusCode, body, ctx.Response.ContentType ?? "");
        }

        [Fact]
        public async Task Should_Return_400_For_ArgumentException()
        {
            var (status, body, ct) = await InvokeAsync(new ArgumentException("bad"));

            status.Should().Be(400);
            ct.Should().Be("application/problem+json");
            body.Should().Contain("\"status\":400");
            body.Should().Contain("bad");
        }

        [Fact]
        public async Task Should_Return_504_For_TaskCanceled_Not_ClientAbort()
        {
            var (status, body, ct) = await InvokeAsync(new TaskCanceledException("timeout"));

            status.Should().Be(504);
            ct.Should().Be("application/problem+json");
            body.Should().Contain("\"status\":504");
        }

        [Fact]
        public async Task Should_Return_429_For_HttpRequestException_TooManyRequests()
        {
            var ex = new HttpRequestException("rate", null, HttpStatusCode.TooManyRequests);
            var (status, body, ct) = await InvokeAsync(ex);

            status.Should().Be(429);
            ct.Should().Be("application/problem+json");
            body.Should().Contain("\"status\":429");
        }

        [Fact]
        public async Task Should_Return_409_For_DbUpdateException()
        {
            var (status, body, ct) = await InvokeAsync(new DbUpdateException("conflict"));

            status.Should().Be(409);
            ct.Should().Be("application/problem+json");
            body.Should().Contain("\"status\":409");
        }

        [Fact]
        public async Task Should_Return_500_For_Unknown_Exception()
        {
            var (status, body, ct) = await InvokeAsync(new Exception("boom"));

            status.Should().Be(500);
            ct.Should().Be("application/problem+json");
            body.Should().Contain("\"status\":500");
        }

        [Fact]
        public async Task Should_Set_TraceId_Extension()
        {
            var (status, body, _) = await InvokeAsync(new Exception("boom"));

            status.Should().Be(500);

            using var doc = JsonDocument.Parse(body);
            doc.RootElement.TryGetProperty("traceId", out _).Should().BeTrue();
        }
    }
}

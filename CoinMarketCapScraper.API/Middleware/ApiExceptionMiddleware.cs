using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text.Json;

namespace CoinMarketCapScraper.API.Middleware
{
    public sealed class ApiExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ApiExceptionMiddleware> _log;

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> log)
        {
            _next = next;
            _log = log;
        }

        public async Task Invoke(HttpContext ctx)
        {
            try
            {
                await _next(ctx);
            }
            catch (OperationCanceledException) when (ctx.RequestAborted.IsCancellationRequested)
            {
                // Client aborted request: don't log as error
                ctx.Response.StatusCode = 499; // common non-standard "Client Closed Request"
            }
            catch (Exception ex)
            {
                var (status, title, detail) = Map(ex, ctx);

                if (status >= 500)
                    _log.LogError(ex, "Unhandled error {Status} on {Method} {Path}", status, ctx.Request.Method, ctx.Request.Path);
                else
                    _log.LogWarning(ex, "Request error {Status} on {Method} {Path}", status, ctx.Request.Method, ctx.Request.Path);

                if (ctx.Response.HasStarted)
                    throw;

                ctx.Response.Clear();
                ctx.Response.StatusCode = status;
                ctx.Response.ContentType = "application/problem+json";

                var problem = new ProblemDetails
                {
                    Status = status,
                    Title = title,
                    Detail = detail,
                    Instance = ctx.Request.Path
                };

                problem.Extensions["traceId"] = ctx.TraceIdentifier;

                await ctx.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOpts));
            }
        }

        private static (int status, string title, string detail) Map(Exception ex, HttpContext ctx)
        {
            // 504: upstream timeout (HttpClient timeout часто = TaskCanceledException)
            if (ex is TaskCanceledException && !ctx.RequestAborted.IsCancellationRequested)
                return (StatusCodes.Status504GatewayTimeout, "Upstream timeout (CoinMarketCap)", "Upstream request timed out.");

            // 400: bad input / invalid cursor token / invalid ranges
            if (ex is ArgumentException or FormatException)
                return (StatusCodes.Status400BadRequest, "Bad request", ex.Message);

            // 409: DB conflict (unique index etc.)
            if (ex is DbUpdateException)
                return (StatusCodes.Status409Conflict, "Database conflict", "Could not save changes.");

            // HttpRequestException with StatusCode (best signal)
            if (ex is HttpRequestException hre && hre.StatusCode is not null)
            {
                if (hre.StatusCode == HttpStatusCode.TooManyRequests)
                    return (StatusCodes.Status429TooManyRequests, "Rate limited by CoinMarketCap", "Too many requests.");

                return (StatusCodes.Status502BadGateway, "Upstream error (CoinMarketCap)", "Upstream request failed.");
            }

            // 502: upstream / scraping / json parse / network
            if (ex is HttpRequestException or JsonException)
                return (StatusCodes.Status502BadGateway, "Upstream error (CoinMarketCap)", ex.Message);

            // default: 500
            return (StatusCodes.Status500InternalServerError, "Internal server error", "Unexpected error.");
        }
    }
}

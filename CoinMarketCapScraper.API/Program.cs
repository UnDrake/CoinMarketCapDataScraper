using CoinMarketCapScraper.API.Middleware;
using CoinMarketCapScraper.Application.Abstractions;
using CoinMarketCapScraper.Infrastructure.Persistence;
using CoinMarketCapScraper.Infrastructure.Scraping;
using CoinMarketCapScraper.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text.Json.Serialization;
using static CoinMarketCapScraper.Infrastructure.Scraping.CoinMarketCap.CoinMarketCapScraperSettings;

namespace CoinMarketCapScraper.API
{   
    public class Program
    {
        // Application entry point: configures DI, middleware pipeline, DB migrations, and runs API host.
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services
                .AddControllers()
                .ConfigureApiBehaviorOptions(o =>
                {
                    o.InvalidModelStateResponseFactory = ctx =>
                    {
                        var problem = new ValidationProblemDetails(ctx.ModelState)
                        {
                            Status = StatusCodes.Status400BadRequest,
                            Title = "Validation failed",
                            Instance = ctx.HttpContext.Request.Path
                        };

                        problem.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;

                        return new BadRequestObjectResult(problem)
                        {
                            ContentTypes = { "application/problem+json" }
                        };
                    };
                })
                .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(c => c.UseInlineDefinitionsForEnums());

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite(
                    builder.Configuration.GetConnectionString("Default"),
                    b => b.MigrationsAssembly("CoinMarketCapScraper.Infrastructure")));

            builder.Services
                .AddHttpClient("cmc", client =>
                {
                    client.BaseAddress = new Uri("https://coinmarketcap.com/");
                    client.Timeout = TimeSpan.FromSeconds(60);
                    client.DefaultRequestHeaders.UserAgent.ParseAdd(Common.UserAgent);
                })
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
                {
                    AutomaticDecompression =
                        DecompressionMethods.GZip |
                        DecompressionMethods.Deflate |
                        DecompressionMethods.Brotli
                });

            builder.Services.AddScoped<ICoinMarketCapHtmlScraper, CoinMarketCapHtmlScraper>();
            builder.Services.AddScoped<ICoinMarketCapJsonScraper, CoinMarketCapJsonScraper>();

            builder.Services.AddScoped<ITokenRefreshService, TokenRefreshService>();
            builder.Services.AddScoped<ITokenQueryService, TokenQueryService>();
            builder.Services.AddScoped<ITokenUpsert, SqliteTokenUpsert>();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseMiddleware<ApiExceptionMiddleware>();

            app.UseHttpsRedirection();
            app.UseAuthorization();
            app.MapControllers();

            if (!app.Environment.IsEnvironment("Testing"))
            {
                using var scope = app.Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Database.Migrate();
            }

            app.Run();
        }
    }
}

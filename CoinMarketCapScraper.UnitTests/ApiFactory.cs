using CoinMarketCapScraper.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoinMarketCapScraper.UnitTests
{
    public sealed class ApiFactory : WebApplicationFactory<CoinMarketCapScraper.API.Program>
    {
        private SqliteConnection? _conn;
        public Action<IServiceCollection>? ConfigureTestServices { get; set; }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureServices(services =>
            {
                var descriptors = services
                    .Where(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>))
                    .ToList();

                foreach (var d in descriptors)
                    services.Remove(d);

                _conn = new SqliteConnection("DataSource=:memory:");
                _conn.Open();

                services.AddDbContext<AppDbContext>(o => o.UseSqlite(_conn));

                var sp = services.BuildServiceProvider();
                using var scope = sp.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Database.EnsureCreated();

                ConfigureTestServices?.Invoke(services);
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _conn?.Dispose();
                _conn = null;
            }
        }
    }
}
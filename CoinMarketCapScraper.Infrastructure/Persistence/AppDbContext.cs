using CoinMarketCapScraper.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoinMarketCapScraper.Infrastructure.Persistence
{
    // EF Core DbContext for the application (SQLite).
    public class AppDbContext : DbContext
    {
        // Tokens table (main storage for scraped + refreshed data).
        public DbSet<Token> Tokens => Set<Token>();

        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        // Model configuration (tables, indexes, conversions).
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Token entity mapping.
            var entity = modelBuilder.Entity<Token>();

            entity.ToTable("Tokens");

            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.CmcId).IsUnique();

            // Query-focused indexes (filters/sorts).
            entity.HasIndex(x => x.Symbol);
            entity.HasIndex(x => x.Name);
            entity.HasIndex(x => x.UpdatedAtUtc);
            entity.HasIndex(x => x.MarketCapUsd);
            entity.HasIndex(x => x.PriceUsd);
            entity.HasIndex(x => x.Volume24hUsd);
            entity.HasIndex(x => x.Change24hPercent);

            // Basic constraints.
            entity.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(x => x.Symbol)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(x => x.UpdatedAtUtc)
                .IsRequired();

            // SQLite: map decimals as REAL (double) to keep queries and indexes simple.
            ConfigureSqliteDecimalAsReal(entity.Property(x => x.PriceUsd), "PriceUsd");
            ConfigureSqliteDecimalAsReal(entity.Property(x => x.MarketCapUsd), "MarketCapUsd");
            ConfigureSqliteDecimalAsReal(entity.Property(x => x.Volume24hUsd), "Volume24hUsd");
            ConfigureSqliteDecimalAsReal(entity.Property(x => x.Change24hPercent), "Change24hPercent");
        }

        // Helper: use REAL (double) instead of TEXT/NUMERIC for SQLite decimals.
        private static void ConfigureSqliteDecimalAsReal(
            PropertyBuilder<decimal> property,
            string columnName)
        {
            property.HasColumnName(columnName)
                    .HasConversion<double>()
                    .HasColumnType("REAL")
                    .IsRequired();
        }
    }
}

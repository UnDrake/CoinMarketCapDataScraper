using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoinMarketCapScraper.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReworkedDbConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tokens_Symbol",
                table: "Tokens");

            migrationBuilder.AlterColumn<double>(
                name: "Volume24hUsd",
                table: "Tokens",
                type: "REAL",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<double>(
                name: "PriceUsd",
                table: "Tokens",
                type: "REAL",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<double>(
                name: "MarketCapUsd",
                table: "Tokens",
                type: "REAL",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<double>(
                name: "Change24hPercent",
                table: "Tokens",
                type: "REAL",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "TEXT");

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_Name",
                table: "Tokens",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_Symbol",
                table: "Tokens",
                column: "Symbol",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_UpdatedAtUtc",
                table: "Tokens",
                column: "UpdatedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tokens_Name",
                table: "Tokens");

            migrationBuilder.DropIndex(
                name: "IX_Tokens_Symbol",
                table: "Tokens");

            migrationBuilder.DropIndex(
                name: "IX_Tokens_UpdatedAtUtc",
                table: "Tokens");

            migrationBuilder.AlterColumn<decimal>(
                name: "Volume24hUsd",
                table: "Tokens",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "REAL");

            migrationBuilder.AlterColumn<decimal>(
                name: "PriceUsd",
                table: "Tokens",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "REAL");

            migrationBuilder.AlterColumn<decimal>(
                name: "MarketCapUsd",
                table: "Tokens",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "REAL");

            migrationBuilder.AlterColumn<decimal>(
                name: "Change24hPercent",
                table: "Tokens",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "REAL");

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_Symbol",
                table: "Tokens",
                column: "Symbol");
        }
    }
}

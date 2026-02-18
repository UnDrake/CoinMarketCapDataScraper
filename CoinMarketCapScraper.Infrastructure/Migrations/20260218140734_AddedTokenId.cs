using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoinMarketCapScraper.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddedTokenId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tokens_Symbol",
                table: "Tokens");

            migrationBuilder.AddColumn<long>(
                name: "CmcId",
                table: "Tokens",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_Change24hPercent",
                table: "Tokens",
                column: "Change24hPercent");

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_CmcId",
                table: "Tokens",
                column: "CmcId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_MarketCapUsd",
                table: "Tokens",
                column: "MarketCapUsd");

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_PriceUsd",
                table: "Tokens",
                column: "PriceUsd");

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_Symbol",
                table: "Tokens",
                column: "Symbol");

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_Volume24hUsd",
                table: "Tokens",
                column: "Volume24hUsd");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tokens_Change24hPercent",
                table: "Tokens");

            migrationBuilder.DropIndex(
                name: "IX_Tokens_CmcId",
                table: "Tokens");

            migrationBuilder.DropIndex(
                name: "IX_Tokens_MarketCapUsd",
                table: "Tokens");

            migrationBuilder.DropIndex(
                name: "IX_Tokens_PriceUsd",
                table: "Tokens");

            migrationBuilder.DropIndex(
                name: "IX_Tokens_Symbol",
                table: "Tokens");

            migrationBuilder.DropIndex(
                name: "IX_Tokens_Volume24hUsd",
                table: "Tokens");

            migrationBuilder.DropColumn(
                name: "CmcId",
                table: "Tokens");

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_Symbol",
                table: "Tokens",
                column: "Symbol",
                unique: true);
        }
    }
}

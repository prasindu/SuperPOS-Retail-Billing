using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SuperPOS.Migrations
{
    /// <inheritdoc />
    public partial class UpdateCartItemTotalLogic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BarcodePrinterName",
                table: "ShopSettings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "ShopSettings",
                keyColumn: "ID",
                keyValue: 1,
                column: "BarcodePrinterName",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BarcodePrinterName",
                table: "ShopSettings");
        }
    }
}

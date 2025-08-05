using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerceHub.OrderService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStockReservationFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "StockReservationExpiresAt",
                table: "Orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StockReservationId",
                table: "Orders",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StockReservationExpiresAt",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "StockReservationId",
                table: "Orders");
        }
    }
}

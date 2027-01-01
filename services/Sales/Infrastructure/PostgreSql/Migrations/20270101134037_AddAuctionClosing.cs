using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sales.Infrastructure.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class AddAuctionClosing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_sales_auctions_PropertyId",
                table: "sales_auctions");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ClosedAt",
                table: "sales_auctions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "sales_auctions",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<string>(
                name: "BrokerEmail",
                table: "sales_auction_properties",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_sales_auctions_PropertyId",
                table: "sales_auctions",
                column: "PropertyId",
                unique: true,
                filter: "\"ClosedAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_sales_auctions_PropertyId",
                table: "sales_auctions");

            migrationBuilder.DropColumn(
                name: "ClosedAt",
                table: "sales_auctions");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "sales_auctions");

            migrationBuilder.DropColumn(
                name: "BrokerEmail",
                table: "sales_auction_properties");

            migrationBuilder.CreateIndex(
                name: "IX_sales_auctions_PropertyId",
                table: "sales_auctions",
                column: "PropertyId",
                unique: true);
        }
    }
}

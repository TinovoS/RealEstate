using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Brokerage.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleOutcome : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SaleFailedAt",
                table: "brokerage_contracts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SaleId",
                table: "brokerage_contracts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SoldAt",
                table: "brokerage_contracts",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SaleFailedAt",
                table: "brokerage_contracts");

            migrationBuilder.DropColumn(
                name: "SaleId",
                table: "brokerage_contracts");

            migrationBuilder.DropColumn(
                name: "SoldAt",
                table: "brokerage_contracts");
        }
    }
}

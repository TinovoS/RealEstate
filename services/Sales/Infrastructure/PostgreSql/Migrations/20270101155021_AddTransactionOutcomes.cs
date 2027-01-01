using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sales.Infrastructure.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionOutcomes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BrokerOutcome",
                table: "sales_transactions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BuyerOutcome",
                table: "sales_transactions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FollowUpAttempt",
                table: "sales_transactions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SoldAt",
                table: "sales_auctions",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BrokerOutcome",
                table: "sales_transactions");

            migrationBuilder.DropColumn(
                name: "BuyerOutcome",
                table: "sales_transactions");

            migrationBuilder.DropColumn(
                name: "FollowUpAttempt",
                table: "sales_transactions");

            migrationBuilder.DropColumn(
                name: "SoldAt",
                table: "sales_auctions");
        }
    }
}

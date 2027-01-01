using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sales.Infrastructure.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_sales_auctions_PropertyId",
                table: "sales_auctions");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FailedAt",
                table: "sales_auctions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "sales_transactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AuctionId = table.Column<Guid>(type: "uuid", nullable: false),
                    PropertyId = table.Column<Guid>(type: "uuid", nullable: false),
                    BrokerId = table.Column<Guid>(type: "uuid", nullable: false),
                    BuyerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    BrokerEmail = table.Column<string>(type: "text", nullable: true),
                    BuyerEmail = table.Column<string>(type: "text", nullable: true),
                    DeclinedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ContactsSentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_transactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sales_transactions_sales_auctions_AuctionId",
                        column: x => x.AuctionId,
                        principalTable: "sales_auctions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql(
                """
                UPDATE sales_auctions SET "FailedAt" = "ClosedAt"
                WHERE "ClosedAt" IS NOT NULL
                  AND NOT EXISTS (SELECT 1 FROM sales_auction_bids WHERE "AuctionId" = sales_auctions."Id");
                """);

            migrationBuilder.CreateIndex(
                name: "IX_sales_auctions_PropertyId",
                table: "sales_auctions",
                column: "PropertyId",
                unique: true,
                filter: "\"FailedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_sales_transactions_AuctionId",
                table: "sales_transactions",
                column: "AuctionId",
                unique: true,
                filter: "\"DeclinedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_sales_transactions_BrokerId",
                table: "sales_transactions",
                column: "BrokerId");

            migrationBuilder.CreateIndex(
                name: "IX_sales_transactions_BuyerId",
                table: "sales_transactions",
                column: "BuyerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sales_transactions");

            migrationBuilder.DropIndex(
                name: "IX_sales_auctions_PropertyId",
                table: "sales_auctions");

            migrationBuilder.DropColumn(
                name: "FailedAt",
                table: "sales_auctions");

            migrationBuilder.CreateIndex(
                name: "IX_sales_auctions_PropertyId",
                table: "sales_auctions",
                column: "PropertyId",
                unique: true,
                filter: "\"ClosedAt\" IS NULL");
        }
    }
}

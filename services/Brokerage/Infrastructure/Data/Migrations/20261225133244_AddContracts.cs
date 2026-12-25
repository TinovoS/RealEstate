using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Brokerage.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddContracts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "brokerage_contracts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PropertyId = table.Column<Guid>(type: "uuid", nullable: false),
                    OfferId = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    BrokerId = table.Column<Guid>(type: "uuid", nullable: false),
                    BrokerEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    AgreedPrice = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    SignedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_brokerage_contracts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_brokerage_contracts_brokerage_broker_offers_OfferId",
                        column: x => x.OfferId,
                        principalTable: "brokerage_broker_offers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_brokerage_contracts_brokerage_open_properties_PropertyId",
                        column: x => x.PropertyId,
                        principalTable: "brokerage_open_properties",
                        principalColumn: "PropertyId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_brokerage_contracts_BrokerId",
                table: "brokerage_contracts",
                column: "BrokerId");

            migrationBuilder.CreateIndex(
                name: "IX_brokerage_contracts_OfferId",
                table: "brokerage_contracts",
                column: "OfferId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_brokerage_contracts_PropertyId",
                table: "brokerage_contracts",
                column: "PropertyId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_brokerage_contracts_SellerId",
                table: "brokerage_contracts",
                column: "SellerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "brokerage_contracts");
        }
    }
}

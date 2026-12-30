using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Brokerage.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBrokerChoice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "BrokerChosenAt",
                table: "brokerage_open_properties",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ChosenOfferId",
                table: "brokerage_open_properties",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SellerEmail",
                table: "brokerage_open_properties",
                type: "character varying(254)",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "brokerage_open_properties",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<string>(
                name: "BrokerName",
                table: "brokerage_broker_offers",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_brokerage_broker_offers_PropertyId",
                table: "brokerage_broker_offers",
                column: "PropertyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_brokerage_broker_offers_PropertyId",
                table: "brokerage_broker_offers");

            migrationBuilder.DropColumn(
                name: "BrokerChosenAt",
                table: "brokerage_open_properties");

            migrationBuilder.DropColumn(
                name: "ChosenOfferId",
                table: "brokerage_open_properties");

            migrationBuilder.DropColumn(
                name: "SellerEmail",
                table: "brokerage_open_properties");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "brokerage_open_properties");

            migrationBuilder.DropColumn(
                name: "BrokerName",
                table: "brokerage_broker_offers");
        }
    }
}

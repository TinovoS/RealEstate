using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Property.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCadastreCheck : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "property_cadastre_checks",
                columns: table => new
                {
                    PropertyId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Encumbrances = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    IsRegisteredInCadastre = table.Column<bool>(type: "boolean", nullable: false),
                    Note = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    OwnerMatchesSeller = table.Column<bool>(type: "boolean", nullable: false),
                    PowerOfAttorneyNote = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    PowerOfAttorneyFileType = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    PowerOfAttorneySizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    PowerOfAttorneyAddedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CheckedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_property_cadastre_checks", x => x.PropertyId);
                    table.ForeignKey(
                        name: "FK_property_cadastre_checks_property_properties_PropertyId",
                        column: x => x.PropertyId,
                        principalTable: "property_properties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "property_cadastre_checks");
        }
    }
}

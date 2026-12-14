using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adnc.Modulith.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class RemoveOptionalOrderRecoveryMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "catalogcompensationlastattemptat",
                table: "mod_ordering_order");

            migrationBuilder.DropColumn(
                name: "catalogcompensationretrycount",
                table: "mod_ordering_order");

            migrationBuilder.DropColumn(
                name: "compensationtimeoutat",
                table: "mod_ordering_order");

            migrationBuilder.DropColumn(
                name: "customercompensationlastattemptat",
                table: "mod_ordering_order");

            migrationBuilder.DropColumn(
                name: "customercompensationretrycount",
                table: "mod_ordering_order");

            migrationBuilder.DropColumn(
                name: "sagatracejson",
                table: "mod_ordering_order");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "catalogcompensationlastattemptat",
                table: "mod_ordering_order",
                type: "datetime(6)",
                nullable: true,
                comment: "");

            migrationBuilder.AddColumn<int>(
                name: "catalogcompensationretrycount",
                table: "mod_ordering_order",
                type: "int",
                nullable: false,
                defaultValue: 0,
                comment: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "compensationtimeoutat",
                table: "mod_ordering_order",
                type: "datetime(6)",
                nullable: true,
                comment: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "customercompensationlastattemptat",
                table: "mod_ordering_order",
                type: "datetime(6)",
                nullable: true,
                comment: "");

            migrationBuilder.AddColumn<int>(
                name: "customercompensationretrycount",
                table: "mod_ordering_order",
                type: "int",
                nullable: false,
                defaultValue: 0,
                comment: "");

            migrationBuilder.AddColumn<string>(
                name: "sagatracejson",
                table: "mod_ordering_order",
                type: "varchar(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "[]",
                comment: "")
                .Annotation("MySql:CharSet", "utf8mb4");
        }
    }
}

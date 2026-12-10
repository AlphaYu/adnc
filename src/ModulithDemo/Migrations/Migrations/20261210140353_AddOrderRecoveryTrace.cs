using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adnc.Modulith.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderRecoveryTrace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "catalogfailurereason",
                table: "mod_ordering_order",
                type: "varchar(128)",
                maxLength: 128,
                nullable: true,
                comment: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "customerfailurereason",
                table: "mod_ordering_order",
                type: "varchar(128)",
                maxLength: 128,
                nullable: true,
                comment: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<long>(
                name: "lasteventid",
                table: "mod_ordering_order",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                comment: "");

            migrationBuilder.AddColumn<string>(
                name: "lasteventname",
                table: "mod_ordering_order",
                type: "varchar(128)",
                maxLength: 128,
                nullable: true,
                comment: "")
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "catalogfailurereason",
                table: "mod_ordering_order");

            migrationBuilder.DropColumn(
                name: "customerfailurereason",
                table: "mod_ordering_order");

            migrationBuilder.DropColumn(
                name: "lasteventid",
                table: "mod_ordering_order");

            migrationBuilder.DropColumn(
                name: "lasteventname",
                table: "mod_ordering_order");
        }
    }
}

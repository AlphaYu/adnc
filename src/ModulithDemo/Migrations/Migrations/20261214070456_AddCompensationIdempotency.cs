using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adnc.Modulith.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddCompensationIdempotency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "mod_catalog_stock_restore_operation",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    orderid = table.Column<long>(type: "bigint", nullable: false, comment: "")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mod_catalog_stock_restore_operation", x => x.id);
                },
                comment: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "mod_customer_refund_operation",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    orderid = table.Column<long>(type: "bigint", nullable: false, comment: "")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mod_customer_refund_operation", x => x.id);
                },
                comment: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ix_mod_catalog_stock_restore_operation_orderid",
                table: "mod_catalog_stock_restore_operation",
                column: "orderid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_mod_customer_refund_operation_orderid",
                table: "mod_customer_refund_operation",
                column: "orderid",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "mod_catalog_stock_restore_operation");

            migrationBuilder.DropTable(
                name: "mod_customer_refund_operation");
        }
    }
}

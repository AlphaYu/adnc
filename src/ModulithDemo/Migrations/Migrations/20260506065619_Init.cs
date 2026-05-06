using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adnc.Modulith.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "mod_catalog_eventtracker",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false, comment: "")
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    createby = table.Column<long>(type: "bigint", nullable: false, comment: "Creator"),
                    createtime = table.Column<DateTime>(type: "datetime(6)", nullable: false, comment: "Creation time / registration time"),
                    eventid = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    trackername = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false, comment: "")
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mod_catalog_eventtracker", x => x.id);
                },
                comment: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "mod_catalog_product",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    createby = table.Column<long>(type: "bigint", nullable: false, comment: "Creator"),
                    createtime = table.Column<DateTime>(type: "datetime(6)", nullable: false, comment: "Creation time / registration time"),
                    modifyby = table.Column<long>(type: "bigint", nullable: false, comment: "Last modifier"),
                    modifytime = table.Column<DateTime>(type: "datetime(6)", nullable: false, comment: "Last modification time"),
                    name = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false, comment: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    price = table.Column<decimal>(type: "decimal(65,30)", nullable: false, comment: ""),
                    stock = table.Column<int>(type: "int", nullable: false, comment: "")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mod_catalog_product", x => x.id);
                },
                comment: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "mod_customer_customer",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    createby = table.Column<long>(type: "bigint", nullable: false, comment: "Creator"),
                    createtime = table.Column<DateTime>(type: "datetime(6)", nullable: false, comment: "Creation time / registration time"),
                    modifyby = table.Column<long>(type: "bigint", nullable: false, comment: "Last modifier"),
                    modifytime = table.Column<DateTime>(type: "datetime(6)", nullable: false, comment: "Last modification time"),
                    account = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false, comment: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    nickname = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false, comment: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    balance = table.Column<decimal>(type: "decimal(65,30)", nullable: false, comment: "")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mod_customer_customer", x => x.id);
                },
                comment: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "mod_customer_eventtracker",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false, comment: "")
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    createby = table.Column<long>(type: "bigint", nullable: false, comment: "Creator"),
                    createtime = table.Column<DateTime>(type: "datetime(6)", nullable: false, comment: "Creation time / registration time"),
                    eventid = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    trackername = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false, comment: "")
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mod_customer_eventtracker", x => x.id);
                },
                comment: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "mod_customer_transaction_log",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    createby = table.Column<long>(type: "bigint", nullable: false, comment: "Creator"),
                    createtime = table.Column<DateTime>(type: "datetime(6)", nullable: false, comment: "Creation time / registration time"),
                    modifyby = table.Column<long>(type: "bigint", nullable: false, comment: "Last modifier"),
                    modifytime = table.Column<DateTime>(type: "datetime(6)", nullable: false, comment: "Last modification time"),
                    customerid = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    account = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false, comment: "")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    exchangetype = table.Column<int>(type: "int", nullable: false, comment: ""),
                    exchagestatus = table.Column<int>(type: "int", nullable: false, comment: ""),
                    changingamount = table.Column<decimal>(type: "decimal(65,30)", nullable: false, comment: ""),
                    amount = table.Column<decimal>(type: "decimal(65,30)", nullable: false, comment: ""),
                    changedamount = table.Column<decimal>(type: "decimal(65,30)", nullable: false, comment: ""),
                    remark = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false, comment: "")
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mod_customer_transaction_log", x => x.id);
                },
                comment: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "mod_ordering_eventtracker",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false, comment: "")
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    createby = table.Column<long>(type: "bigint", nullable: false, comment: "Creator"),
                    createtime = table.Column<DateTime>(type: "datetime(6)", nullable: false, comment: "Creation time / registration time"),
                    eventid = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    trackername = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false, comment: "")
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mod_ordering_eventtracker", x => x.id);
                },
                comment: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "mod_ordering_order",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    createby = table.Column<long>(type: "bigint", nullable: false, comment: "Creator"),
                    createtime = table.Column<DateTime>(type: "datetime(6)", nullable: false, comment: "Creation time / registration time"),
                    modifyby = table.Column<long>(type: "bigint", nullable: false, comment: "Last modifier"),
                    modifytime = table.Column<DateTime>(type: "datetime(6)", nullable: false, comment: "Last modification time"),
                    customerid = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    productid = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    quantity = table.Column<int>(type: "int", nullable: false, comment: ""),
                    unitprice = table.Column<decimal>(type: "decimal(65,30)", nullable: false, comment: ""),
                    totalamount = table.Column<decimal>(type: "decimal(65,30)", nullable: false, comment: ""),
                    customerconfirmed = table.Column<bool>(type: "tinyint(1)", nullable: false, comment: ""),
                    catalogconfirmed = table.Column<bool>(type: "tinyint(1)", nullable: false, comment: ""),
                    customerfailed = table.Column<bool>(type: "tinyint(1)", nullable: false, comment: ""),
                    catalogfailed = table.Column<bool>(type: "tinyint(1)", nullable: false, comment: ""),
                    customercompensationrequested = table.Column<bool>(type: "tinyint(1)", nullable: false, comment: ""),
                    catalogcompensationrequested = table.Column<bool>(type: "tinyint(1)", nullable: false, comment: ""),
                    customercompensated = table.Column<bool>(type: "tinyint(1)", nullable: false, comment: ""),
                    catalogcompensated = table.Column<bool>(type: "tinyint(1)", nullable: false, comment: ""),
                    status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false, comment: "")
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mod_ordering_order", x => x.id);
                },
                comment: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "mod_ordering_order_item",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    orderid = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    productid = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    quantity = table.Column<int>(type: "int", nullable: false, comment: "")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mod_ordering_order_item", x => x.id);
                    table.ForeignKey(
                        name: "fk_mod_ordering_order_item_mod_ordering_order_orderid",
                        column: x => x.orderid,
                        principalTable: "mod_ordering_order",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ix_mod_catalog_eventtracker_eventid_trackername",
                table: "mod_catalog_eventtracker",
                columns: new[] { "eventid", "trackername" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_mod_customer_eventtracker_eventid_trackername",
                table: "mod_customer_eventtracker",
                columns: new[] { "eventid", "trackername" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_mod_ordering_eventtracker_eventid_trackername",
                table: "mod_ordering_eventtracker",
                columns: new[] { "eventid", "trackername" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_mod_ordering_order_item_orderid",
                table: "mod_ordering_order_item",
                column: "orderid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "mod_catalog_eventtracker");

            migrationBuilder.DropTable(
                name: "mod_catalog_product");

            migrationBuilder.DropTable(
                name: "mod_customer_customer");

            migrationBuilder.DropTable(
                name: "mod_customer_eventtracker");

            migrationBuilder.DropTable(
                name: "mod_customer_transaction_log");

            migrationBuilder.DropTable(
                name: "mod_ordering_eventtracker");

            migrationBuilder.DropTable(
                name: "mod_ordering_order_item");

            migrationBuilder.DropTable(
                name: "mod_ordering_order");
        }
    }
}

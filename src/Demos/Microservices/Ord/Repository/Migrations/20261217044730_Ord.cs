using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adnc.Demo.Ord.Repository.Migrations
{
    /// <inheritdoc />
    public partial class Ord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "order",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    rowversion = table.Column<DateTime>(type: "timestamp(6)", rowVersion: true, nullable: false, comment: ""),
                    createby = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    createtime = table.Column<DateTime>(type: "datetime(6)", nullable: false, comment: ""),
                    customerid = table.Column<long>(type: "bigint", nullable: false, comment: "Customer ID"),
                    amount = table.Column<decimal>(type: "decimal(18,4)", nullable: false, comment: "Order amount"),
                    remark = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: true, comment: "Remark")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    statuscode = table.Column<int>(type: "int", nullable: false),
                    statuschangesreason = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    receivername = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    receiverphone = table.Column<string>(type: "varchar(11)", maxLength: 11, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    receiveraddress = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order", x => x.id);
                },
                comment: "Order")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "sys_eventtracker",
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
                    table.PrimaryKey("pk_sys_eventtracker", x => x.id);
                },
                comment: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "orderitem",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false, comment: ""),
                    orderid = table.Column<long>(type: "bigint", nullable: false, comment: "Order ID"),
                    productid = table.Column<long>(type: "bigint", nullable: false),
                    productname = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    productprice = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    count = table.Column<int>(type: "int", nullable: false, comment: "Quantity")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_orderitem", x => x.id);
                    table.ForeignKey(
                        name: "fk_orderitem_order_orderid",
                        column: x => x.orderid,
                        principalTable: "order",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Order item")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ix_orderitem_orderid",
                table: "orderitem",
                column: "orderid");

            migrationBuilder.CreateIndex(
                name: "ix_sys_eventtracker_eventid_trackername",
                table: "sys_eventtracker",
                columns: new[] { "eventid", "trackername" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "orderitem");

            migrationBuilder.DropTable(
                name: "sys_eventtracker");

            migrationBuilder.DropTable(
                name: "order");
        }
    }
}

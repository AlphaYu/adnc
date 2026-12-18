using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adnc.Demo.Cust.Api.Migrations
{
    /// <inheritdoc />
    public partial class Cust : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterTable(
                name: "cust_transactionlog",
                comment: "Customer finance change log",
                oldComment: "Customer finance change log")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterTable(
                name: "cust_finance",
                comment: "Customer finance table",
                oldComment: "Customer finance table")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterTable(
                name: "cust_eventtracker",
                comment: "",
                oldComment: "Event tracking/processing info")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterTable(
                name: "cust_customer",
                comment: "Customer table",
                oldComment: "Customer table")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "remark",
                table: "cust_transactionlog",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(64)",
                oldMaxLength: 64,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "cust_transactionlog",
                type: "datetime(6)",
                nullable: false,
                comment: "Creation time / registration time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Created time/registered time");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "cust_transactionlog",
                type: "bigint",
                nullable: false,
                comment: "Creator",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Created by");

            migrationBuilder.AlterColumn<string>(
                name: "account",
                table: "cust_transactionlog",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldMaxLength: 16,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "cust_finance",
                type: "datetime(6)",
                nullable: false,
                comment: "Last modification time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Last modified time");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "cust_finance",
                type: "bigint",
                nullable: false,
                comment: "Last modifier",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Last modified by");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "cust_finance",
                type: "datetime(6)",
                nullable: false,
                comment: "Creation time / registration time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Created time/registered time");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "cust_finance",
                type: "bigint",
                nullable: false,
                comment: "Creator",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Created by");

            migrationBuilder.AlterColumn<string>(
                name: "account",
                table: "cust_finance",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldMaxLength: 16,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "trackername",
                table: "cust_eventtracker",
                type: "varchar(50)",
                maxLength: 50,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(50)",
                oldMaxLength: 50,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "cust_eventtracker",
                type: "datetime(6)",
                nullable: false,
                comment: "Creation time / registration time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Created time/registered time");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "cust_eventtracker",
                type: "bigint",
                nullable: false,
                comment: "Creator",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Created by");

            migrationBuilder.AlterColumn<string>(
                name: "realname",
                table: "cust_customer",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldMaxLength: 16,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "password",
                table: "cust_customer",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "nickname",
                table: "cust_customer",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldMaxLength: 16,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "cust_customer",
                type: "datetime(6)",
                nullable: false,
                comment: "Last modification time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Last modified time");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "cust_customer",
                type: "bigint",
                nullable: false,
                comment: "Last modifier",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Last modified by");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "cust_customer",
                type: "datetime(6)",
                nullable: false,
                comment: "Creation time / registration time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Created time/registered time");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "cust_customer",
                type: "bigint",
                nullable: false,
                comment: "Creator",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Created by");

            migrationBuilder.AlterColumn<string>(
                name: "account",
                table: "cust_customer",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldMaxLength: 16,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterTable(
                name: "cust_transactionlog",
                comment: "Customer finance change log",
                oldComment: "Customer finance change log")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterTable(
                name: "cust_finance",
                comment: "Customer finance table",
                oldComment: "Customer finance table")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterTable(
                name: "cust_eventtracker",
                comment: "Event tracking/processing info",
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterTable(
                name: "cust_customer",
                comment: "Customer table",
                oldComment: "Customer table")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "remark",
                table: "cust_transactionlog",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(64)",
                oldMaxLength: 64,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "cust_transactionlog",
                type: "datetime(6)",
                nullable: false,
                comment: "Created time/registered time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Creation time / registration time");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "cust_transactionlog",
                type: "bigint",
                nullable: false,
                comment: "Created by",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Creator");

            migrationBuilder.AlterColumn<string>(
                name: "account",
                table: "cust_transactionlog",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldMaxLength: 16,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "cust_finance",
                type: "datetime(6)",
                nullable: false,
                comment: "Last modified time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Last modification time");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "cust_finance",
                type: "bigint",
                nullable: false,
                comment: "Last modified by",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Last modifier");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "cust_finance",
                type: "datetime(6)",
                nullable: false,
                comment: "Created time/registered time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Creation time / registration time");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "cust_finance",
                type: "bigint",
                nullable: false,
                comment: "Created by",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Creator");

            migrationBuilder.AlterColumn<string>(
                name: "account",
                table: "cust_finance",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldMaxLength: 16,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "trackername",
                table: "cust_eventtracker",
                type: "varchar(50)",
                maxLength: 50,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(50)",
                oldMaxLength: 50,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "cust_eventtracker",
                type: "datetime(6)",
                nullable: false,
                comment: "Created time/registered time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Creation time / registration time");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "cust_eventtracker",
                type: "bigint",
                nullable: false,
                comment: "Created by",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Creator");

            migrationBuilder.AlterColumn<string>(
                name: "realname",
                table: "cust_customer",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldMaxLength: 16,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "password",
                table: "cust_customer",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "nickname",
                table: "cust_customer",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldMaxLength: 16,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "cust_customer",
                type: "datetime(6)",
                nullable: false,
                comment: "Last modified time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Last modification time");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "cust_customer",
                type: "bigint",
                nullable: false,
                comment: "Last modified by",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Last modifier");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "cust_customer",
                type: "datetime(6)",
                nullable: false,
                comment: "Created time/registered time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Creation time / registration time");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "cust_customer",
                type: "bigint",
                nullable: false,
                comment: "Created by",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Creator");

            migrationBuilder.AlterColumn<string>(
                name: "account",
                table: "cust_customer",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldMaxLength: 16,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");
        }
    }
}

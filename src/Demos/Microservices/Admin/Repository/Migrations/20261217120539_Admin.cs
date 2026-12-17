using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Adnc.Demo.Admin.Repository.Migrations
{
    /// <inheritdoc />
    public partial class Admin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterTable(
                name: "sys_user",
                comment: "Administrator",
                oldComment: "Administrator")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterTable(
                name: "sys_role_user_relation",
                comment: "User-role relation",
                oldComment: "User-role relation")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterTable(
                name: "sys_role_menu_relation",
                comment: "Menu-role relation",
                oldComment: "Menu-role relation")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterTable(
                name: "sys_role",
                comment: "Role",
                oldComment: "Role")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterTable(
                name: "sys_organization",
                comment: "Organization",
                oldComment: "Department")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterTable(
                name: "sys_menu",
                comment: "Menu",
                oldComment: "Menu")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterTable(
                name: "sys_eventtracker",
                comment: "",
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterTable(
                name: "sys_dictionary_data",
                comment: "Dictionary data",
                oldComment: "Dictionary data")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterTable(
                name: "sys_dictionary",
                comment: "Dictionary",
                oldComment: "Dictionary")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterTable(
                name: "sys_config",
                comment: "System parameter",
                oldComment: "System parameter")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "salt",
                table: "sys_user",
                type: "varchar(6)",
                maxLength: 6,
                nullable: false,
                comment: "Password salt",
                oldClrType: typeof(string),
                oldType: "varchar(6)",
                oldMaxLength: 6,
                oldComment: "Password salt")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "password",
                table: "sys_user",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                comment: "Password",
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldComment: "Password")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "sys_user",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                comment: "Name",
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldComment: "Name")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "sys_user",
                type: "datetime(6)",
                nullable: false,
                comment: "Last modification time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "sys_user",
                type: "bigint",
                nullable: false,
                comment: "Last modifier",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "");

            migrationBuilder.AlterColumn<string>(
                name: "mobile",
                table: "sys_user",
                type: "varchar(11)",
                maxLength: 11,
                nullable: false,
                comment: "Mobile number",
                oldClrType: typeof(string),
                oldType: "varchar(11)",
                oldMaxLength: 11,
                oldComment: "Mobile number")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "email",
                table: "sys_user",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                comment: "email",
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldComment: "email")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "sys_user",
                type: "datetime(6)",
                nullable: false,
                comment: "Creation time / registration time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "sys_user",
                type: "bigint",
                nullable: false,
                comment: "Creator",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "");

            migrationBuilder.AlterColumn<string>(
                name: "avatar",
                table: "sys_user",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                comment: "Avatar path",
                oldClrType: typeof(string),
                oldType: "varchar(128)",
                oldMaxLength: 128,
                oldComment: "Avatar path")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "account",
                table: "sys_user",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                comment: "Account",
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldComment: "Account")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "sys_role",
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

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "sys_role",
                type: "datetime(6)",
                nullable: false,
                comment: "Last modification time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "sys_role",
                type: "bigint",
                nullable: false,
                comment: "Last modifier",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "sys_role",
                type: "datetime(6)",
                nullable: false,
                comment: "Creation time / registration time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "sys_role",
                type: "bigint",
                nullable: false,
                comment: "Creator",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "");

            migrationBuilder.AlterColumn<string>(
                name: "code",
                table: "sys_role",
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
                name: "parentids",
                table: "sys_organization",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(128)",
                oldMaxLength: 128,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "sys_organization",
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

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "sys_organization",
                type: "datetime(6)",
                nullable: false,
                comment: "Last modification time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "sys_organization",
                type: "bigint",
                nullable: false,
                comment: "Last modifier",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "sys_organization",
                type: "datetime(6)",
                nullable: false,
                comment: "Creation time / registration time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "sys_organization",
                type: "bigint",
                nullable: false,
                comment: "Creator",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "");

            migrationBuilder.AlterColumn<string>(
                name: "code",
                table: "sys_organization",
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
                name: "type",
                table: "sys_menu",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                comment: "Menu type",
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldMaxLength: 16,
                oldComment: "Menu type")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "routepath",
                table: "sys_menu",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                comment: "Route path",
                oldClrType: typeof(string),
                oldType: "varchar(64)",
                oldMaxLength: 64,
                oldComment: "Route path")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "routename",
                table: "sys_menu",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                comment: "Route name",
                oldClrType: typeof(string),
                oldType: "varchar(64)",
                oldMaxLength: 64,
                oldComment: "Route name")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "redirect",
                table: "sys_menu",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                comment: "Redirect route path",
                oldClrType: typeof(string),
                oldType: "varchar(128)",
                oldMaxLength: 128,
                oldComment: "Redirect route path")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "perm",
                table: "sys_menu",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                comment: "Permission code",
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldComment: "Permission code")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "parentids",
                table: "sys_menu",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                comment: "Parent menu ID path",
                oldClrType: typeof(string),
                oldType: "varchar(128)",
                oldMaxLength: 128,
                oldComment: "Parent menu ID path")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "params",
                table: "sys_menu",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                comment: "Route parameters",
                oldClrType: typeof(string),
                oldType: "varchar(128)",
                oldMaxLength: 128,
                oldComment: "Route parameters")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "sys_menu",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                comment: "Name",
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldComment: "Name")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "sys_menu",
                type: "datetime(6)",
                nullable: false,
                comment: "Last modification time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "sys_menu",
                type: "bigint",
                nullable: false,
                comment: "Last modifier",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "");

            migrationBuilder.AlterColumn<string>(
                name: "icon",
                table: "sys_menu",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                comment: "Icon",
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldComment: "Icon")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "sys_menu",
                type: "datetime(6)",
                nullable: false,
                comment: "Creation time / registration time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "sys_menu",
                type: "bigint",
                nullable: false,
                comment: "Creator",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "");

            migrationBuilder.AlterColumn<string>(
                name: "component",
                table: "sys_menu",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                comment: "Component configuration",
                oldClrType: typeof(string),
                oldType: "varchar(64)",
                oldMaxLength: 64,
                oldComment: "Component configuration")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "trackername",
                table: "sys_eventtracker",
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
                table: "sys_eventtracker",
                type: "datetime(6)",
                nullable: false,
                comment: "Creation time / registration time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "sys_eventtracker",
                type: "bigint",
                nullable: false,
                comment: "Creator",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "");

            migrationBuilder.AlterColumn<string>(
                name: "value",
                table: "sys_dictionary_data",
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
                name: "tagtype",
                table: "sys_dictionary_data",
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

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "sys_dictionary_data",
                type: "datetime(6)",
                nullable: false,
                comment: "Last modification time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "sys_dictionary_data",
                type: "bigint",
                nullable: false,
                comment: "Last modifier",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "");

            migrationBuilder.AlterColumn<string>(
                name: "label",
                table: "sys_dictionary_data",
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
                name: "dictcode",
                table: "sys_dictionary_data",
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

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "sys_dictionary_data",
                type: "datetime(6)",
                nullable: false,
                comment: "Creation time / registration time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "sys_dictionary_data",
                type: "bigint",
                nullable: false,
                comment: "Creator",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "");

            migrationBuilder.AlterColumn<string>(
                name: "remark",
                table: "sys_dictionary",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(128)",
                oldMaxLength: 128,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "sys_dictionary",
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

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "sys_dictionary",
                type: "datetime(6)",
                nullable: false,
                comment: "Last modification time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "sys_dictionary",
                type: "bigint",
                nullable: false,
                comment: "Last modifier",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "sys_dictionary",
                type: "datetime(6)",
                nullable: false,
                comment: "Creation time / registration time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "sys_dictionary",
                type: "bigint",
                nullable: false,
                comment: "Creator",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "");

            migrationBuilder.AlterColumn<string>(
                name: "code",
                table: "sys_dictionary",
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
                name: "value",
                table: "sys_config",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                comment: "Parameter value",
                oldClrType: typeof(string),
                oldType: "varchar(128)",
                oldMaxLength: 128,
                oldComment: "Parameter value")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "remark",
                table: "sys_config",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                comment: "Remark",
                oldClrType: typeof(string),
                oldType: "varchar(128)",
                oldMaxLength: 128,
                oldComment: "Remark")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "sys_config",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                comment: "Parameter name",
                oldClrType: typeof(string),
                oldType: "varchar(64)",
                oldMaxLength: 64,
                oldComment: "Parameter name")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "sys_config",
                type: "datetime(6)",
                nullable: false,
                comment: "Last modification time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "sys_config",
                type: "bigint",
                nullable: false,
                comment: "Last modifier",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "");

            migrationBuilder.AlterColumn<string>(
                name: "key",
                table: "sys_config",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                comment: "Parameter key",
                oldClrType: typeof(string),
                oldType: "varchar(64)",
                oldMaxLength: 64,
                oldComment: "Parameter key")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4 ");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "sys_config",
                type: "datetime(6)",
                nullable: false,
                comment: "Creation time / registration time",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "sys_config",
                type: "bigint",
                nullable: false,
                comment: "Creator",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterTable(
                name: "sys_user",
                comment: "Administrator",
                oldComment: "Administrator")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterTable(
                name: "sys_role_user_relation",
                comment: "User-role relation",
                oldComment: "User-role relation")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterTable(
                name: "sys_role_menu_relation",
                comment: "Menu-role relation",
                oldComment: "Menu-role relation")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterTable(
                name: "sys_role",
                comment: "Role",
                oldComment: "Role")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterTable(
                name: "sys_organization",
                comment: "Department",
                oldComment: "Organization")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterTable(
                name: "sys_menu",
                comment: "Menu",
                oldComment: "Menu")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterTable(
                name: "sys_eventtracker",
                comment: "",
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterTable(
                name: "sys_dictionary_data",
                comment: "Dictionary data",
                oldComment: "Dictionary data")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterTable(
                name: "sys_dictionary",
                comment: "Dictionary",
                oldComment: "Dictionary")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterTable(
                name: "sys_config",
                comment: "System parameter",
                oldComment: "System parameter")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "salt",
                table: "sys_user",
                type: "varchar(6)",
                maxLength: 6,
                nullable: false,
                comment: "Password salt",
                oldClrType: typeof(string),
                oldType: "varchar(6)",
                oldMaxLength: 6,
                oldComment: "Password salt")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "password",
                table: "sys_user",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                comment: "Password",
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldComment: "Password")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "sys_user",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                comment: "Name",
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldComment: "Name")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "sys_user",
                type: "datetime(6)",
                nullable: false,
                comment: "",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Last modification time");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "sys_user",
                type: "bigint",
                nullable: false,
                comment: "",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Last modifier");

            migrationBuilder.AlterColumn<string>(
                name: "mobile",
                table: "sys_user",
                type: "varchar(11)",
                maxLength: 11,
                nullable: false,
                comment: "Mobile number",
                oldClrType: typeof(string),
                oldType: "varchar(11)",
                oldMaxLength: 11,
                oldComment: "Mobile number")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "email",
                table: "sys_user",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                comment: "email",
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldComment: "email")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "sys_user",
                type: "datetime(6)",
                nullable: false,
                comment: "",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Creation time / registration time");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "sys_user",
                type: "bigint",
                nullable: false,
                comment: "",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Creator");

            migrationBuilder.AlterColumn<string>(
                name: "avatar",
                table: "sys_user",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                comment: "Avatar path",
                oldClrType: typeof(string),
                oldType: "varchar(128)",
                oldMaxLength: 128,
                oldComment: "Avatar path")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "account",
                table: "sys_user",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                comment: "Account",
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldComment: "Account")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "sys_role",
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

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "sys_role",
                type: "datetime(6)",
                nullable: false,
                comment: "",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Last modification time");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "sys_role",
                type: "bigint",
                nullable: false,
                comment: "",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Last modifier");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "sys_role",
                type: "datetime(6)",
                nullable: false,
                comment: "",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Creation time / registration time");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "sys_role",
                type: "bigint",
                nullable: false,
                comment: "",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Creator");

            migrationBuilder.AlterColumn<string>(
                name: "code",
                table: "sys_role",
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
                name: "parentids",
                table: "sys_organization",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(128)",
                oldMaxLength: 128,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "sys_organization",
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

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "sys_organization",
                type: "datetime(6)",
                nullable: false,
                comment: "",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Last modification time");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "sys_organization",
                type: "bigint",
                nullable: false,
                comment: "",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Last modifier");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "sys_organization",
                type: "datetime(6)",
                nullable: false,
                comment: "",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Creation time / registration time");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "sys_organization",
                type: "bigint",
                nullable: false,
                comment: "",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Creator");

            migrationBuilder.AlterColumn<string>(
                name: "code",
                table: "sys_organization",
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
                name: "type",
                table: "sys_menu",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                comment: "Menu type",
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldMaxLength: 16,
                oldComment: "Menu type")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "routepath",
                table: "sys_menu",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                comment: "Route path",
                oldClrType: typeof(string),
                oldType: "varchar(64)",
                oldMaxLength: 64,
                oldComment: "Route path")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "routename",
                table: "sys_menu",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                comment: "Route name",
                oldClrType: typeof(string),
                oldType: "varchar(64)",
                oldMaxLength: 64,
                oldComment: "Route name")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "redirect",
                table: "sys_menu",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                comment: "Redirect route path",
                oldClrType: typeof(string),
                oldType: "varchar(128)",
                oldMaxLength: 128,
                oldComment: "Redirect route path")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "perm",
                table: "sys_menu",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                comment: "Permission code",
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldComment: "Permission code")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "parentids",
                table: "sys_menu",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                comment: "Parent menu ID path",
                oldClrType: typeof(string),
                oldType: "varchar(128)",
                oldMaxLength: 128,
                oldComment: "Parent menu ID path")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "params",
                table: "sys_menu",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                comment: "Route parameters",
                oldClrType: typeof(string),
                oldType: "varchar(128)",
                oldMaxLength: 128,
                oldComment: "Route parameters")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "sys_menu",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                comment: "Name",
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldComment: "Name")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "sys_menu",
                type: "datetime(6)",
                nullable: false,
                comment: "",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Last modification time");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "sys_menu",
                type: "bigint",
                nullable: false,
                comment: "",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Last modifier");

            migrationBuilder.AlterColumn<string>(
                name: "icon",
                table: "sys_menu",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                comment: "Icon",
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32,
                oldComment: "Icon")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "sys_menu",
                type: "datetime(6)",
                nullable: false,
                comment: "",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Creation time / registration time");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "sys_menu",
                type: "bigint",
                nullable: false,
                comment: "",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Creator");

            migrationBuilder.AlterColumn<string>(
                name: "component",
                table: "sys_menu",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                comment: "Component configuration",
                oldClrType: typeof(string),
                oldType: "varchar(64)",
                oldMaxLength: 64,
                oldComment: "Component configuration")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "trackername",
                table: "sys_eventtracker",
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
                table: "sys_eventtracker",
                type: "datetime(6)",
                nullable: false,
                comment: "",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Creation time / registration time");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "sys_eventtracker",
                type: "bigint",
                nullable: false,
                comment: "",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Creator");

            migrationBuilder.AlterColumn<string>(
                name: "value",
                table: "sys_dictionary_data",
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
                name: "tagtype",
                table: "sys_dictionary_data",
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

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "sys_dictionary_data",
                type: "datetime(6)",
                nullable: false,
                comment: "",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Last modification time");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "sys_dictionary_data",
                type: "bigint",
                nullable: false,
                comment: "",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Last modifier");

            migrationBuilder.AlterColumn<string>(
                name: "label",
                table: "sys_dictionary_data",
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
                name: "dictcode",
                table: "sys_dictionary_data",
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

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "sys_dictionary_data",
                type: "datetime(6)",
                nullable: false,
                comment: "",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Creation time / registration time");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "sys_dictionary_data",
                type: "bigint",
                nullable: false,
                comment: "",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Creator");

            migrationBuilder.AlterColumn<string>(
                name: "remark",
                table: "sys_dictionary",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                comment: "",
                oldClrType: typeof(string),
                oldType: "varchar(128)",
                oldMaxLength: 128,
                oldComment: "")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "sys_dictionary",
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

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "sys_dictionary",
                type: "datetime(6)",
                nullable: false,
                comment: "",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Last modification time");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "sys_dictionary",
                type: "bigint",
                nullable: false,
                comment: "",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Last modifier");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "sys_dictionary",
                type: "datetime(6)",
                nullable: false,
                comment: "",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Creation time / registration time");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "sys_dictionary",
                type: "bigint",
                nullable: false,
                comment: "",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Creator");

            migrationBuilder.AlterColumn<string>(
                name: "code",
                table: "sys_dictionary",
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
                name: "value",
                table: "sys_config",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                comment: "Parameter value",
                oldClrType: typeof(string),
                oldType: "varchar(128)",
                oldMaxLength: 128,
                oldComment: "Parameter value")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "remark",
                table: "sys_config",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                comment: "Remark",
                oldClrType: typeof(string),
                oldType: "varchar(128)",
                oldMaxLength: 128,
                oldComment: "Remark")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "sys_config",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                comment: "Parameter name",
                oldClrType: typeof(string),
                oldType: "varchar(64)",
                oldMaxLength: 64,
                oldComment: "Parameter name")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<DateTime>(
                name: "modifytime",
                table: "sys_config",
                type: "datetime(6)",
                nullable: false,
                comment: "",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Last modification time");

            migrationBuilder.AlterColumn<long>(
                name: "modifyby",
                table: "sys_config",
                type: "bigint",
                nullable: false,
                comment: "",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Last modifier");

            migrationBuilder.AlterColumn<string>(
                name: "key",
                table: "sys_config",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                comment: "Parameter key",
                oldClrType: typeof(string),
                oldType: "varchar(64)",
                oldMaxLength: 64,
                oldComment: "Parameter key")
                .Annotation("MySql:CharSet", "utf8mb4 ")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<DateTime>(
                name: "createtime",
                table: "sys_config",
                type: "datetime(6)",
                nullable: false,
                comment: "",
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldComment: "Creation time / registration time");

            migrationBuilder.AlterColumn<long>(
                name: "createby",
                table: "sys_config",
                type: "bigint",
                nullable: false,
                comment: "",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Creator");
        }
    }
}

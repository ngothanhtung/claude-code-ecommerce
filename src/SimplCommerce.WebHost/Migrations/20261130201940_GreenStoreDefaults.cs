using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SimplCommerce.WebHost.Migrations;

/// <inheritdoc />
public partial class _20261130201940_GreenStoreDefaults : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.UpdateData(
            table: "Core_AppSetting",
            keyColumn: "Id",
            keyValue: "Global.CurrencyCulture",
            column: "Value",
            value: "vi-VN");

        migrationBuilder.UpdateData(
            table: "Core_AppSetting",
            keyColumn: "Id",
            keyValue: "Global.CurrencyDecimalPlace",
            column: "Value",
            value: "0");

        migrationBuilder.UpdateData(
            table: "Core_AppSetting",
            keyColumn: "Id",
            keyValue: "Theme",
            column: "Value",
            value: "GreenStore");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.UpdateData(
            table: "Core_AppSetting",
            keyColumn: "Id",
            keyValue: "Global.CurrencyCulture",
            column: "Value",
            value: "en-US");

        migrationBuilder.UpdateData(
            table: "Core_AppSetting",
            keyColumn: "Id",
            keyValue: "Global.CurrencyDecimalPlace",
            column: "Value",
            value: "2");

        migrationBuilder.UpdateData(
            table: "Core_AppSetting",
            keyColumn: "Id",
            keyValue: "Theme",
            column: "Value",
            value: "Generic");
    }
}

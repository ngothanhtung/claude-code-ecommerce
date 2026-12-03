using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261203142153_StorefrontMapAndAnalyticsSettings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Global.AssetBundling");

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "GoogleAppKey",
            column: "IsVisibleInCommonSettingPage",
            value: true);

        migrationBuilder.InsertData(
            table: "t_vibecommerce_core_app_settings",
            columns: new[] { "Id", "IsVisibleInCommonSettingPage", "Module", "Value" },
            values: new object[,]
            {
                { "Analytics.GoogleMeasurementId", true, "Core", "" },
                { "Contact.MapLocation", true, "Contact", "10.8019304,106.639198" }
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Analytics.GoogleMeasurementId");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Contact.MapLocation");

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "GoogleAppKey",
            column: "IsVisibleInCommonSettingPage",
            value: false);

        migrationBuilder.InsertData(
            table: "t_vibecommerce_core_app_settings",
            columns: new[] { "Id", "IsVisibleInCommonSettingPage", "Module", "Value" },
            values: new object[] { "Global.AssetBundling", true, "Core", "false" });
    }
}

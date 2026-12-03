using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261203141151_FixFreeShippingSettingsJson : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.UpdateData(
            table: "t_vibecommerce_shipping_shipping_providers",
            keyColumn: "Id",
            keyValue: "FreeShip",
            column: "AdditionalSettings",
            value: "{\"MinimumOrderAmount\": 1}");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.UpdateData(
            table: "t_vibecommerce_shipping_shipping_providers",
            keyColumn: "Id",
            keyValue: "FreeShip",
            column: "AdditionalSettings",
            value: "{MinimumOrderAmount : 1}");
    }
}

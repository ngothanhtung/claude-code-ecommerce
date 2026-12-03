using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VibeCommerce.Migrations.Migrations;

/// <summary>
/// Vietnamese provinces and wards now use their official code as Id (administrative units since 1 July 2025,
/// loaded by LocationSeed in the migrator). The seed's "Hồ Chí Minh" moves from Id 1 (the code of Hà Nội) to 79,
/// and its old districts "Quận 1"/"Quận 2" (district level abolished) are removed. References are moved first;
/// addresses that pointed at those districts keep the province and lose the district.
/// </summary>
public partial class _20261203133138_VietnamAdministrativeUnits2025 : Migration
{
    private static readonly string[] ProvinceReferences =
    [
        "t_vibecommerce_core_addresses",
        "t_vibecommerce_orders_order_addresses",
        "t_vibecommerce_shipping_table_rate_price_and_destinations",
        "t_vibecommerce_tax_tax_rates"
    ];

    private static readonly string[] DistrictReferences =
    [
        "t_vibecommerce_core_addresses",
        "t_vibecommerce_orders_order_addresses",
        "t_vibecommerce_shipping_table_rate_price_and_destinations"
    ];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            INSERT INTO "t_vibecommerce_core_state_or_provinces" ("Id", "Code", "CountryId", "Name", "Type")
            VALUES (79, '79', 'VN', 'Hồ Chí Minh', 'Thành phố')
            ON CONFLICT ("Id") DO UPDATE SET "Code" = EXCLUDED."Code", "CountryId" = EXCLUDED."CountryId", "Name" = EXCLUDED."Name", "Type" = EXCLUDED."Type";
            """);

        foreach (var table in DistrictReferences)
        {
            migrationBuilder.Sql($"""UPDATE "{table}" SET "DistrictId" = NULL WHERE "DistrictId" IN (SELECT "Id" FROM "t_vibecommerce_core_districts" WHERE "StateOrProvinceId" = 1);""");
        }

        foreach (var table in ProvinceReferences)
        {
            migrationBuilder.Sql($"""UPDATE "{table}" SET "StateOrProvinceId" = 79 WHERE "StateOrProvinceId" = 1;""");
        }

        migrationBuilder.Sql("""DELETE FROM "t_vibecommerce_core_districts" WHERE "StateOrProvinceId" = 1;""");
        migrationBuilder.Sql("""DELETE FROM "t_vibecommerce_core_state_or_provinces" WHERE "Id" = 1;""");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            table: "t_vibecommerce_core_state_or_provinces",
            columns: new[] { "Id", "Code", "CountryId", "Name", "Type" },
            values: new object[] { 1L, null, "VN", "Hồ Chí Minh", "Thành Phố" });

        migrationBuilder.InsertData(
            table: "t_vibecommerce_core_districts",
            columns: new[] { "Id", "Location", "Name", "StateOrProvinceId", "Type" },
            values: new object[,]
            {
                { 1L, null, "Quận 1", 1L, "Quận" },
                { 2L, null, "Quận 2", 1L, "Quận" }
            });

        foreach (var table in DistrictReferences)
        {
            migrationBuilder.Sql($"""UPDATE "{table}" SET "DistrictId" = NULL WHERE "DistrictId" IN (SELECT "Id" FROM "t_vibecommerce_core_districts" WHERE "StateOrProvinceId" = 79);""");
        }

        foreach (var table in ProvinceReferences)
        {
            migrationBuilder.Sql($"""UPDATE "{table}" SET "StateOrProvinceId" = 1 WHERE "StateOrProvinceId" = 79;""");
        }

        migrationBuilder.Sql("""DELETE FROM "t_vibecommerce_core_districts" WHERE "StateOrProvinceId" = 79;""");
        migrationBuilder.Sql("""DELETE FROM "t_vibecommerce_core_state_or_provinces" WHERE "Id" = 79;""");
    }
}

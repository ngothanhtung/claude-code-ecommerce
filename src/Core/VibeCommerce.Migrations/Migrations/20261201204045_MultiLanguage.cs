using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261201204045_MultiLanguage : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Localization_Resource_CultureId",
            table: "Localization_Resource");

        // Languages that already exist stay enabled.
        migrationBuilder.AddColumn<bool>(
            name: "IsEnabled",
            table: "Localization_Culture",
            type: "boolean",
            nullable: false,
            defaultValue: true);

        migrationBuilder.UpdateData(
            table: "Core_AppSetting",
            keyColumn: "Id",
            keyValue: "Global.DefaultCultureAdminUI",
            columns: new[] { "IsVisibleInCommonSettingPage", "Value" },
            values: new object[] { false, "vi-VN" });

        migrationBuilder.UpdateData(
            table: "Core_AppSetting",
            keyColumn: "Id",
            keyValue: "Global.DefaultCultureUI",
            columns: new[] { "IsVisibleInCommonSettingPage", "Value" },
            values: new object[] { false, "vi-VN" });

        migrationBuilder.UpdateData(
            table: "Localization_Culture",
            keyColumn: "Id",
            keyValue: "en-US",
            columns: new[] { "IsEnabled", "Name" },
            values: new object[] { true, "English" });

        // vi-VN may have been added by hand before this migration.
        migrationBuilder.Sql("""
            INSERT INTO "Localization_Culture" ("Id", "IsEnabled", "Name") VALUES ('vi-VN', TRUE, 'Tiếng Việt')
            ON CONFLICT ("Id") DO NOTHING;
            """);

        // The old localizer stored every unknown key in the current language with Value = Key, which made
        // untranslated strings look translated; LocalizationSeed adds the real translations afterwards.
        // Duplicates are removed before the unique index.
        migrationBuilder.Sql("""
            DELETE FROM "Localization_Resource" WHERE "CultureId" <> 'en-US' AND "Value" = "Key";
            DELETE FROM "Localization_Resource" a USING "Localization_Resource" b
            WHERE a."CultureId" = b."CultureId" AND a."Key" = b."Key" AND a."Id" > b."Id";
            """);

        migrationBuilder.CreateIndex(
            name: "IX_Localization_Resource_CultureId_Key",
            table: "Localization_Resource",
            columns: new[] { "CultureId", "Key" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Localization_Resource_CultureId_Key",
            table: "Localization_Resource");

        migrationBuilder.Sql("""
            DELETE FROM "Localization_Resource" WHERE "CultureId" = 'vi-VN';
            DELETE FROM "Localization_LocalizedContentProperty" WHERE "CultureId" = 'vi-VN';
            """);

        migrationBuilder.DeleteData(
            table: "Localization_Culture",
            keyColumn: "Id",
            keyValue: "vi-VN");

        migrationBuilder.DropColumn(
            name: "IsEnabled",
            table: "Localization_Culture");

        migrationBuilder.UpdateData(
            table: "Core_AppSetting",
            keyColumn: "Id",
            keyValue: "Global.DefaultCultureAdminUI",
            columns: new[] { "IsVisibleInCommonSettingPage", "Value" },
            values: new object[] { true, "en-US" });

        migrationBuilder.UpdateData(
            table: "Core_AppSetting",
            keyColumn: "Id",
            keyValue: "Global.DefaultCultureUI",
            columns: new[] { "IsVisibleInCommonSettingPage", "Value" },
            values: new object[] { true, "en-US" });

        migrationBuilder.UpdateData(
            table: "Localization_Culture",
            keyColumn: "Id",
            keyValue: "en-US",
            column: "Name",
            value: "English (US)");

        migrationBuilder.CreateIndex(
            name: "IX_Localization_Resource_CultureId",
            table: "Localization_Resource",
            column: "CultureId");
    }
}

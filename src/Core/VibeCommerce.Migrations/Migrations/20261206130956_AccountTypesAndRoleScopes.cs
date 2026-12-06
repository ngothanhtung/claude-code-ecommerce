using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261206130956_AccountTypesAndRoleScopes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "AccountType",
            table: "t_vibecommerce_core_users",
            type: "integer",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.AddColumn<bool>(
            name: "IsActive",
            table: "t_vibecommerce_core_users",
            type: "boolean",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<string>(
            name: "Description",
            table: "t_vibecommerce_core_roles",
            type: "character varying(450)",
            maxLength: 450,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsSystem",
            table: "t_vibecommerce_core_roles",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<int>(
            name: "Scope",
            table: "t_vibecommerce_core_roles",
            type: "integer",
            nullable: false,
            defaultValue: 2);

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_roles",
            keyColumn: "Id",
            keyValue: 1L,
            columns: new[] { "Description", "IsSystem", "Scope" },
            values: new object[] { "Full access to the back office.", true, 2 });

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_roles",
            keyColumn: "Id",
            keyValue: 2L,
            columns: new[] { "Description", "IsSystem", "Scope" },
            values: new object[] { "Registered shopper.", true, 1 });

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_roles",
            keyColumn: "Id",
            keyValue: 3L,
            columns: new[] { "Description", "IsSystem", "Scope" },
            values: new object[] { "Anonymous shopper (cart without an account).", true, 1 });

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_roles",
            keyColumn: "Id",
            keyValue: 4L,
            columns: new[] { "Description", "IsSystem", "Scope" },
            values: new object[] { "Vendor user (vendor portal).", true, 3 });

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_users",
            keyColumn: "Id",
            keyValue: 2L,
            columns: new[] { "AccountType", "IsActive" },
            values: new object[] { 2, true });

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_users",
            keyColumn: "Id",
            keyValue: 10L,
            columns: new[] { "AccountType", "IsActive" },
            values: new object[] { 2, true });

        // Existing accounts: back-office users by their former role (admin = staff, vendor = vendor user), others stay customers.
        migrationBuilder.Sql("""
            UPDATE "t_vibecommerce_core_users" SET "AccountType" = 2
            WHERE "Id" IN (SELECT "UserId" FROM "t_vibecommerce_core_user_roles" WHERE "RoleId" = 1);
            UPDATE "t_vibecommerce_core_users" SET "AccountType" = 3
            WHERE "AccountType" = 1 AND "Id" IN (SELECT "UserId" FROM "t_vibecommerce_core_user_roles" WHERE "RoleId" = 4);
            DELETE FROM "t_vibecommerce_core_user_roles" ur USING "t_vibecommerce_core_users" u, "t_vibecommerce_core_roles" r
            WHERE ur."UserId" = u."Id" AND ur."RoleId" = r."Id" AND r."Scope" <> u."AccountType";
            """);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_users_AccountType",
            table: "t_vibecommerce_core_users",
            column: "AccountType");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_core_users_AccountType",
            table: "t_vibecommerce_core_users");

        migrationBuilder.DropColumn(
            name: "AccountType",
            table: "t_vibecommerce_core_users");

        migrationBuilder.DropColumn(
            name: "IsActive",
            table: "t_vibecommerce_core_users");

        migrationBuilder.DropColumn(
            name: "Description",
            table: "t_vibecommerce_core_roles");

        migrationBuilder.DropColumn(
            name: "IsSystem",
            table: "t_vibecommerce_core_roles");

        migrationBuilder.DropColumn(
            name: "Scope",
            table: "t_vibecommerce_core_roles");
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261207100203_ShipperPortal : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(
            name: "ShipperId",
            table: "t_vibecommerce_shipments_shipments",
            type: "bigint",
            nullable: true);

        // Roles have been editable in the admin: a store may already hold a custom role with Id 5 or named "shipper".
        // A custom "shipper" is renamed, and a role holding Id 5 moves to a new id (its permissions and holders follow).
        migrationBuilder.Sql("""
            DO $$
            DECLARE
                seq text := pg_get_serial_sequence('t_vibecommerce_core_roles', 'Id');
                new_id bigint;
                old_name varchar(256);
                current_value bigint;
            BEGIN
                UPDATE t_vibecommerce_core_roles
                   SET "Name" = left("Name", 240) || ' (custom)', "NormalizedName" = left("NormalizedName", 240) || ' (CUSTOM)'
                 WHERE "NormalizedName" = 'SHIPPER' AND "Id" <> 5;

                IF EXISTS (SELECT 1 FROM t_vibecommerce_core_roles WHERE "Id" = 5) THEN
                    EXECUTE format('SELECT last_value FROM %s', seq) INTO current_value;
                    PERFORM setval(seq, GREATEST((SELECT max("Id") FROM t_vibecommerce_core_roles), 5, current_value));
                    new_id := nextval(seq);
                    SELECT "NormalizedName" INTO old_name FROM t_vibecommerce_core_roles WHERE "Id" = 5;
                    INSERT INTO t_vibecommerce_core_roles ("Id", "Name", "NormalizedName", "ConcurrencyStamp", "Description", "IsSystem", "Scope")
                        SELECT new_id, "Name", 'MOVING~5', "ConcurrencyStamp", "Description", "IsSystem", "Scope"
                          FROM t_vibecommerce_core_roles WHERE "Id" = 5;
                    UPDATE t_vibecommerce_core_role_claims SET "RoleId" = new_id WHERE "RoleId" = 5;
                    UPDATE t_vibecommerce_core_user_roles SET "RoleId" = new_id WHERE "RoleId" = 5;
                    DELETE FROM t_vibecommerce_core_roles WHERE "Id" = 5;
                    UPDATE t_vibecommerce_core_roles SET "NormalizedName" = old_name WHERE "Id" = new_id;
                END IF;
            END $$;
            """);

        migrationBuilder.InsertData(
            table: "t_vibecommerce_core_roles",
            columns: new[] { "Id", "ConcurrencyStamp", "Description", "IsSystem", "Name", "NormalizedName", "Scope" },
            values: new object[] { 5L, "3f0c6d1e-5a2b-4c7e-9d81-6b2f4e8a1c93", "The shop's delivery person (shipper portal).", true, "shipper", "SHIPPER", 4 });

        // New roles must never be given the seeded id.
        migrationBuilder.Sql("""
            DO $$
            DECLARE
                seq text := pg_get_serial_sequence('t_vibecommerce_core_roles', 'Id');
                current_value bigint;
            BEGIN
                EXECUTE format('SELECT last_value FROM %s', seq) INTO current_value;
                PERFORM setval(seq, GREATEST((SELECT max("Id") FROM t_vibecommerce_core_roles), 5, current_value));
            END $$;
            """);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_shipments_shipments_ShipperId_Status",
            table: "t_vibecommerce_shipments_shipments",
            columns: new[] { "ShipperId", "Status" });

        migrationBuilder.AddForeignKey(
            name: "FK_t_vibecommerce_shipments_shipments_t_vibecommerce_core_use~1",
            table: "t_vibecommerce_shipments_shipments",
            column: "ShipperId",
            principalTable: "t_vibecommerce_core_users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_t_vibecommerce_shipments_shipments_t_vibecommerce_core_use~1",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_shipments_shipments_ShipperId_Status",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_roles",
            keyColumn: "Id",
            keyValue: 5L);

        migrationBuilder.DropColumn(
            name: "ShipperId",
            table: "t_vibecommerce_shipments_shipments");
    }
}

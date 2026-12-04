using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261204010324_WidgetPlacements : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "t_vibecommerce_core_widget_placements",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                WidgetInstanceId = table.Column<long>(type: "bigint", nullable: false),
                WidgetZoneId = table.Column<long>(type: "bigint", nullable: false),
                DisplayOrder = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_core_widget_placements", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_core_widget_placements_t_vibecommerce_core_w~",
                    column: x => x.WidgetInstanceId,
                    principalTable: "t_vibecommerce_core_widget_instances",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_core_widget_placements_t_vibecommerce_core_~1",
                    column: x => x.WidgetZoneId,
                    principalTable: "t_vibecommerce_core_widget_zones",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_widget_placements_WidgetInstanceId_Widg~",
            table: "t_vibecommerce_core_widget_placements",
            columns: new[] { "WidgetInstanceId", "WidgetZoneId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_widget_placements_WidgetZoneId_DisplayO~",
            table: "t_vibecommerce_core_widget_placements",
            columns: new[] { "WidgetZoneId", "DisplayOrder" });

        // Every widget keeps its zone and order as its first placement.
        migrationBuilder.Sql("""
            INSERT INTO t_vibecommerce_core_widget_placements ("WidgetInstanceId", "WidgetZoneId", "DisplayOrder")
            SELECT "Id", "WidgetZoneId", "DisplayOrder" FROM t_vibecommerce_core_widget_instances;
            """);

        migrationBuilder.DropForeignKey(
            name: "FK_t_vibecommerce_core_widget_instances_t_vibecommerce_core_w~1",
            table: "t_vibecommerce_core_widget_instances");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_core_widget_instances_WidgetZoneId",
            table: "t_vibecommerce_core_widget_instances");

        migrationBuilder.DropColumn(
            name: "DisplayOrder",
            table: "t_vibecommerce_core_widget_instances");

        migrationBuilder.DropColumn(
            name: "WidgetZoneId",
            table: "t_vibecommerce_core_widget_instances");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "DisplayOrder",
            table: "t_vibecommerce_core_widget_instances",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<long>(
            name: "WidgetZoneId",
            table: "t_vibecommerce_core_widget_instances",
            type: "bigint",
            nullable: false,
            defaultValue: 0L);

        // Back to one zone per widget: the first placement.
        migrationBuilder.Sql("""
            UPDATE t_vibecommerce_core_widget_instances w SET "WidgetZoneId" = p."WidgetZoneId", "DisplayOrder" = p."DisplayOrder"
            FROM (SELECT DISTINCT ON ("WidgetInstanceId") * FROM t_vibecommerce_core_widget_placements ORDER BY "WidgetInstanceId", "Id") p
            WHERE p."WidgetInstanceId" = w."Id";
            """);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_widget_instances_WidgetZoneId",
            table: "t_vibecommerce_core_widget_instances",
            column: "WidgetZoneId");

        migrationBuilder.AddForeignKey(
            name: "FK_t_vibecommerce_core_widget_instances_t_vibecommerce_core_w~1",
            table: "t_vibecommerce_core_widget_instances",
            column: "WidgetZoneId",
            principalTable: "t_vibecommerce_core_widget_zones",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.DropTable(
            name: "t_vibecommerce_core_widget_placements");
    }
}

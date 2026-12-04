using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261204015432_WidgetCategories : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_t_vibecommerce_core_widget_instances_t_vibecommerce_core_wi~",
            table: "t_vibecommerce_core_widget_instances");

        migrationBuilder.AddColumn<long>(
            name: "WidgetCategoryId",
            table: "t_vibecommerce_core_widget_instances",
            type: "bigint",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_core_widget_categories",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                Description = table.Column<string>(type: "text", nullable: true),
                DisplayOrder = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_core_widget_categories", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_widget_instances_WidgetCategoryId",
            table: "t_vibecommerce_core_widget_instances",
            column: "WidgetCategoryId");

        migrationBuilder.AddForeignKey(
            name: "FK_t_vibecommerce_core_widget_instances_t_vibecommerce_core_wi~",
            table: "t_vibecommerce_core_widget_instances",
            column: "WidgetCategoryId",
            principalTable: "t_vibecommerce_core_widget_categories",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);

        migrationBuilder.AddForeignKey(
            name: "FK_t_vibecommerce_core_widget_instances_t_vibecommerce_core_w~1",
            table: "t_vibecommerce_core_widget_instances",
            column: "WidgetId",
            principalTable: "t_vibecommerce_core_widgets",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_t_vibecommerce_core_widget_instances_t_vibecommerce_core_wi~",
            table: "t_vibecommerce_core_widget_instances");

        migrationBuilder.DropForeignKey(
            name: "FK_t_vibecommerce_core_widget_instances_t_vibecommerce_core_w~1",
            table: "t_vibecommerce_core_widget_instances");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_core_widget_categories");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_core_widget_instances_WidgetCategoryId",
            table: "t_vibecommerce_core_widget_instances");

        migrationBuilder.DropColumn(
            name: "WidgetCategoryId",
            table: "t_vibecommerce_core_widget_instances");

        migrationBuilder.AddForeignKey(
            name: "FK_t_vibecommerce_core_widget_instances_t_vibecommerce_core_wi~",
            table: "t_vibecommerce_core_widget_instances",
            column: "WidgetId",
            principalTable: "t_vibecommerce_core_widgets",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }
}

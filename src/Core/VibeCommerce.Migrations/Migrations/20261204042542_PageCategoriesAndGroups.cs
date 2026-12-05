using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261204042542_PageCategoriesAndGroups : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "DisplayOrder",
            table: "t_vibecommerce_cms_pages",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<long>(
            name: "PageCategoryId",
            table: "t_vibecommerce_cms_pages",
            type: "bigint",
            nullable: true);

        migrationBuilder.AddColumn<long>(
            name: "PageGroupId",
            table: "t_vibecommerce_cms_pages",
            type: "bigint",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_cms_page_categories",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                Slug = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                Description = table.Column<string>(type: "text", nullable: true),
                ParentId = table.Column<long>(type: "bigint", nullable: true),
                DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                IsPublished = table.Column<bool>(type: "boolean", nullable: false),
                MetaTitle = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                MetaDescription = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_cms_page_categories", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_cms_page_categories_t_vibecommerce_cms_page_~",
                    column: x => x.ParentId,
                    principalTable: "t_vibecommerce_cms_page_categories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_cms_page_groups",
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
                table.PrimaryKey("PK_t_vibecommerce_cms_page_groups", x => x.Id);
            });

        migrationBuilder.InsertData(
            table: "t_vibecommerce_core_entity_types",
            columns: new[] { "Id", "AreaName", "IsMenuable", "RoutingAction", "RoutingController" },
            values: new object[] { "PageCategory", "Cms", true, "PageCategoryDetail", "PageCategory" });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_cms_pages_PageCategoryId",
            table: "t_vibecommerce_cms_pages",
            column: "PageCategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_cms_pages_PageGroupId",
            table: "t_vibecommerce_cms_pages",
            column: "PageGroupId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_cms_page_categories_ParentId",
            table: "t_vibecommerce_cms_page_categories",
            column: "ParentId");

        migrationBuilder.AddForeignKey(
            name: "FK_t_vibecommerce_cms_pages_t_vibecommerce_cms_page_categories~",
            table: "t_vibecommerce_cms_pages",
            column: "PageCategoryId",
            principalTable: "t_vibecommerce_cms_page_categories",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);

        migrationBuilder.AddForeignKey(
            name: "FK_t_vibecommerce_cms_pages_t_vibecommerce_cms_page_groups_Pag~",
            table: "t_vibecommerce_cms_pages",
            column: "PageGroupId",
            principalTable: "t_vibecommerce_cms_page_groups",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_t_vibecommerce_cms_pages_t_vibecommerce_cms_page_categories~",
            table: "t_vibecommerce_cms_pages");

        migrationBuilder.DropForeignKey(
            name: "FK_t_vibecommerce_cms_pages_t_vibecommerce_cms_page_groups_Pag~",
            table: "t_vibecommerce_cms_pages");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_cms_page_categories");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_cms_page_groups");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_cms_pages_PageCategoryId",
            table: "t_vibecommerce_cms_pages");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_cms_pages_PageGroupId",
            table: "t_vibecommerce_cms_pages");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_entity_types",
            keyColumn: "Id",
            keyValue: "PageCategory");

        migrationBuilder.DropColumn(
            name: "DisplayOrder",
            table: "t_vibecommerce_cms_pages");

        migrationBuilder.DropColumn(
            name: "PageCategoryId",
            table: "t_vibecommerce_cms_pages");

        migrationBuilder.DropColumn(
            name: "PageGroupId",
            table: "t_vibecommerce_cms_pages");
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261202121039_RemoveVariantIdentifiers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Ean",
            table: "t_vibecommerce_catalog_products");

        migrationBuilder.DropColumn(
            name: "Material",
            table: "t_vibecommerce_catalog_products");

        migrationBuilder.DropColumn(
            name: "Upc",
            table: "t_vibecommerce_catalog_products");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Ean",
            table: "t_vibecommerce_catalog_products",
            type: "character varying(32)",
            maxLength: 32,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Material",
            table: "t_vibecommerce_catalog_products",
            type: "character varying(450)",
            maxLength: 450,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Upc",
            table: "t_vibecommerce_catalog_products",
            type: "character varying(32)",
            maxLength: 32,
            nullable: true);
    }
}

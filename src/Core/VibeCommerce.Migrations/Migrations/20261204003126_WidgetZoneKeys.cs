using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261204003126_WidgetZoneKeys : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "CustomDescription",
            table: "t_vibecommerce_core_widget_zones",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "CustomName",
            table: "t_vibecommerce_core_widget_zones",
            type: "character varying(450)",
            maxLength: 450,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Key",
            table: "t_vibecommerce_core_widget_zones",
            type: "character varying(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "Page",
            table: "t_vibecommerce_core_widget_zones",
            type: "character varying(50)",
            maxLength: 50,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Themes",
            table: "t_vibecommerce_core_widget_zones",
            type: "text",
            nullable: true);

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_widget_zones",
            keyColumn: "Id",
            keyValue: 1L,
            columns: new[] { "CustomDescription", "CustomName", "Description", "Key", "Name", "Page", "Themes" },
            values: new object[] { null, null, "Right below the header: hero banner, carousel.", "home-featured", "Home page top", "Home", null });

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_widget_zones",
            keyColumn: "Id",
            keyValue: 2L,
            columns: new[] { "CustomDescription", "CustomName", "Description", "Key", "Name", "Page", "Themes" },
            values: new object[] { null, null, "Main content of the home page.", "home-main", "Home page middle", "Home", null });

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_widget_zones",
            keyColumn: "Id",
            keyValue: 3L,
            columns: new[] { "CustomDescription", "CustomName", "Description", "Key", "Name", "Page", "Themes" },
            values: new object[] { null, null, "After the main content of the home page.", "home-after-main", "Home page bottom", "Home", null });

        migrationBuilder.InsertData(
            table: "t_vibecommerce_core_widget_zones",
            columns: new[] { "Id", "CustomDescription", "CustomName", "Description", "Key", "Name", "Page", "Themes" },
            values: new object[,]
            {
                { 4L, null, null, "Above the product list of every category.", "category-top", "Category page top", "Category", null },
                { 5L, null, null, "Below the product list of every category.", "category-bottom", "Category page bottom", "Category", null },
                { 6L, null, null, "After the description and specifications, before related products.", "product-after-details", "Below product details", "Product", null },
                { 7L, null, null, "Below the cart, e.g. suggestions to add.", "cart-bottom", "Cart bottom", "Cart", null },
                { 8L, null, null, "Above the footer of every page.", "footer-top", "Above the footer", "AllPages", null }
            });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_widget_zones_Key",
            table: "t_vibecommerce_core_widget_zones",
            column: "Key",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_core_widget_zones_Key",
            table: "t_vibecommerce_core_widget_zones");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_widget_zones",
            keyColumn: "Id",
            keyValue: 4L);

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_widget_zones",
            keyColumn: "Id",
            keyValue: 5L);

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_widget_zones",
            keyColumn: "Id",
            keyValue: 6L);

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_widget_zones",
            keyColumn: "Id",
            keyValue: 7L);

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_widget_zones",
            keyColumn: "Id",
            keyValue: 8L);

        migrationBuilder.DropColumn(
            name: "CustomDescription",
            table: "t_vibecommerce_core_widget_zones");

        migrationBuilder.DropColumn(
            name: "CustomName",
            table: "t_vibecommerce_core_widget_zones");

        migrationBuilder.DropColumn(
            name: "Key",
            table: "t_vibecommerce_core_widget_zones");

        migrationBuilder.DropColumn(
            name: "Page",
            table: "t_vibecommerce_core_widget_zones");

        migrationBuilder.DropColumn(
            name: "Themes",
            table: "t_vibecommerce_core_widget_zones");

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_widget_zones",
            keyColumn: "Id",
            keyValue: 1L,
            columns: new[] { "Description", "Name" },
            values: new object[] { null, "Home Featured" });

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_widget_zones",
            keyColumn: "Id",
            keyValue: 2L,
            columns: new[] { "Description", "Name" },
            values: new object[] { null, "Home Main Content" });

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_widget_zones",
            keyColumn: "Id",
            keyValue: 3L,
            columns: new[] { "Description", "Name" },
            values: new object[] { null, "Home After Main Content" });
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261204004049_CheckoutZonesRichTextWidget : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            table: "t_vibecommerce_core_widget_zones",
            columns: new[] { "Id", "CustomDescription", "CustomName", "Description", "Key", "Name", "Page", "Themes" },
            values: new object[,]
            {
                { 9L, null, null, "Above the cart items, e.g. a free-shipping notice.", "cart-top", "Top of cart", "Cart", null },
                { 10L, null, null, "Above the delivery and payment forms, e.g. delivery times.", "checkout-top", "Checkout top", "Checkout", null },
                { 11L, null, null, "Below the order summary while checking out, e.g. return policy, secure payment.", "checkout-sidebar", "Checkout sidebar", "Checkout", null },
                { 12L, null, null, "Below the thank-you message after an order is placed.", "checkout-success", "Order placed", "Checkout", null }
            });

        migrationBuilder.InsertData(
            table: "t_vibecommerce_core_widgets",
            columns: new[] { "Id", "CreateUrl", "CreatedOn", "EditUrl", "IsPublished", "Name", "ViewComponentName" },
            values: new object[] { "RichTextWidget", "widget-richtext-create", new DateTimeOffset(new DateTime(2026, 12, 4, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "widget-richtext-edit", false, "Rich Text Widget", "RichTextWidget" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_widget_zones",
            keyColumn: "Id",
            keyValue: 9L);

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_widget_zones",
            keyColumn: "Id",
            keyValue: 10L);

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_widget_zones",
            keyColumn: "Id",
            keyValue: 11L);

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_widget_zones",
            keyColumn: "Id",
            keyValue: 12L);

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_widgets",
            keyColumn: "Id",
            keyValue: "RichTextWidget");
    }
}

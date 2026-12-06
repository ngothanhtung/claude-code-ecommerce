using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261205105921_GiftCards : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "GiftCardInfo",
            table: "t_vibecommerce_shopping_cart_cart_items",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "GiftCardAmount",
            table: "t_vibecommerce_orders_orders",
            type: "numeric",
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<string>(
            name: "GiftCardInfo",
            table: "t_vibecommerce_orders_order_items",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "GiftCardCodes",
            table: "t_vibecommerce_checkouts_checkouts",
            type: "character varying(1000)",
            maxLength: 1000,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "GiftCardInfo",
            table: "t_vibecommerce_checkouts_checkout_items",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "GiftCardType",
            table: "t_vibecommerce_catalog_products",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<bool>(
            name: "IsGiftCard",
            table: "t_vibecommerce_catalog_products",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pricing_gift_cards",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Type = table.Column<int>(type: "integer", nullable: false),
                Amount = table.Column<decimal>(type: "numeric", nullable: false),
                RemainingAmount = table.Column<decimal>(type: "numeric", nullable: false),
                IsActivated = table.Column<bool>(type: "boolean", nullable: false),
                Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                RecipientName = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                RecipientEmail = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                SenderName = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                SenderEmail = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                Message = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                IsRecipientNotified = table.Column<bool>(type: "boolean", nullable: false),
                PurchasedWithOrderId = table.Column<long>(type: "bigint", nullable: true),
                PurchasedWithOrderItemId = table.Column<long>(type: "bigint", nullable: true),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LatestUpdatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pricing_gift_cards", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pricing_gift_cards_t_vibecommerce_orders_ord~",
                    column: x => x.PurchasedWithOrderId,
                    principalTable: "t_vibecommerce_orders_orders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pricing_gift_cards_t_vibecommerce_orders_or~1",
                    column: x => x.PurchasedWithOrderItemId,
                    principalTable: "t_vibecommerce_orders_order_items",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pricing_gift_card_usages",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                GiftCardId = table.Column<long>(type: "bigint", nullable: false),
                OrderId = table.Column<long>(type: "bigint", nullable: false),
                UsedAmount = table.Column<decimal>(type: "numeric", nullable: false),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ReturnedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pricing_gift_card_usages", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pricing_gift_card_usages_t_vibecommerce_orde~",
                    column: x => x.OrderId,
                    principalTable: "t_vibecommerce_orders_orders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pricing_gift_card_usages_t_vibecommerce_pric~",
                    column: x => x.GiftCardId,
                    principalTable: "t_vibecommerce_pricing_gift_cards",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.InsertData(
            table: "t_vibecommerce_core_app_settings",
            columns: new[] { "Id", "IsVisibleInCommonSettingPage", "Module", "Value" },
            values: new object[,]
            {
                { "GiftCards.ActivationOrderStatus", false, "Pricing", "30" },
                { "GiftCards.AllowCheckBalance", false, "Pricing", "true" },
                { "GiftCards.DeactivateOnCancel", false, "Pricing", "true" },
                { "GiftCards.NotifyRecipientOnActivation", false, "Pricing", "true" },
                { "GiftCards.ShowGiftCardBox", false, "Pricing", "true" }
            });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pricing_gift_card_usages_GiftCardId",
            table: "t_vibecommerce_pricing_gift_card_usages",
            column: "GiftCardId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pricing_gift_card_usages_OrderId",
            table: "t_vibecommerce_pricing_gift_card_usages",
            column: "OrderId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pricing_gift_cards_Code",
            table: "t_vibecommerce_pricing_gift_cards",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pricing_gift_cards_PurchasedWithOrderId",
            table: "t_vibecommerce_pricing_gift_cards",
            column: "PurchasedWithOrderId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pricing_gift_cards_PurchasedWithOrderItemId",
            table: "t_vibecommerce_pricing_gift_cards",
            column: "PurchasedWithOrderItemId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "t_vibecommerce_pricing_gift_card_usages");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pricing_gift_cards");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "GiftCards.ActivationOrderStatus");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "GiftCards.AllowCheckBalance");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "GiftCards.DeactivateOnCancel");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "GiftCards.NotifyRecipientOnActivation");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "GiftCards.ShowGiftCardBox");

        migrationBuilder.DropColumn(
            name: "GiftCardInfo",
            table: "t_vibecommerce_shopping_cart_cart_items");

        migrationBuilder.DropColumn(
            name: "GiftCardAmount",
            table: "t_vibecommerce_orders_orders");

        migrationBuilder.DropColumn(
            name: "GiftCardInfo",
            table: "t_vibecommerce_orders_order_items");

        migrationBuilder.DropColumn(
            name: "GiftCardCodes",
            table: "t_vibecommerce_checkouts_checkouts");

        migrationBuilder.DropColumn(
            name: "GiftCardInfo",
            table: "t_vibecommerce_checkouts_checkout_items");

        migrationBuilder.DropColumn(
            name: "GiftCardType",
            table: "t_vibecommerce_catalog_products");

        migrationBuilder.DropColumn(
            name: "IsGiftCard",
            table: "t_vibecommerce_catalog_products");
    }
}

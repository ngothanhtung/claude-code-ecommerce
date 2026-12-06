using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261206101344_AffiliateTiersRulesShortLinks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_orders_affiliate_commissions_OrderId",
            table: "t_vibecommerce_orders_affiliate_commissions");

        migrationBuilder.AddColumn<int>(
            name: "Kind",
            table: "t_vibecommerce_orders_affiliate_commissions",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<bool>(
            name: "IsTierLocked",
            table: "t_vibecommerce_core_affiliates",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<long>(
            name: "TierId",
            table: "t_vibecommerce_core_affiliates",
            type: "bigint",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_core_affiliate_short_links",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AffiliateId = table.Column<long>(type: "bigint", nullable: false),
                Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                Path = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                Clicks = table.Column<int>(type: "integer", nullable: false),
                LastClickedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_core_affiliate_short_links", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_core_affiliate_short_links_t_vibecommerce_co~",
                    column: x => x.AffiliateId,
                    principalTable: "t_vibecommerce_core_affiliates",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_core_affiliate_tiers",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Rate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                MinSales = table.Column<decimal>(type: "numeric", nullable: false),
                Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LatestUpdatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_core_affiliate_tiers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_orders_affiliate_commission_items",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CommissionId = table.Column<long>(type: "bigint", nullable: false),
                OrderItemId = table.Column<long>(type: "bigint", nullable: false),
                ProductId = table.Column<long>(type: "bigint", nullable: false),
                ProductName = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                Quantity = table.Column<int>(type: "integer", nullable: false),
                BaseAmount = table.Column<decimal>(type: "numeric", nullable: false),
                Rate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                Amount = table.Column<decimal>(type: "numeric", nullable: false),
                RateSource = table.Column<int>(type: "integer", nullable: false),
                RateSourceName = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_orders_affiliate_commission_items", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_orders_affiliate_commission_items_t_vibecomm~",
                    column: x => x.CommissionId,
                    principalTable: "t_vibecommerce_orders_affiliate_commissions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_orders_affiliate_commission_rules",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                TargetType = table.Column<int>(type: "integer", nullable: false),
                TargetId = table.Column<long>(type: "bigint", nullable: false),
                Rate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LatestUpdatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_orders_affiliate_commission_rules", x => x.Id);
            });

        migrationBuilder.InsertData(
            table: "t_vibecommerce_core_app_settings",
            columns: new[] { "Id", "IsVisibleInCommonSettingPage", "Module", "Value" },
            values: new object[,]
            {
                { "Affiliates.ClawbackAfterPayout", false, "Core", "true" },
                { "Affiliates.TierPeriodDays", false, "Core", "0" }
            });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_affiliate_commissions_OrderId",
            table: "t_vibecommerce_orders_affiliate_commissions",
            column: "OrderId",
            unique: true,
            filter: "\"Kind\" = 0");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_affiliate_commissions_OrderId_Kind",
            table: "t_vibecommerce_orders_affiliate_commissions",
            columns: new[] { "OrderId", "Kind" });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_affiliates_TierId",
            table: "t_vibecommerce_core_affiliates",
            column: "TierId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_affiliate_short_links_AffiliateId",
            table: "t_vibecommerce_core_affiliate_short_links",
            column: "AffiliateId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_affiliate_short_links_Code",
            table: "t_vibecommerce_core_affiliate_short_links",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_affiliate_tiers_MinSales",
            table: "t_vibecommerce_core_affiliate_tiers",
            column: "MinSales");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_affiliate_commission_items_Commission~",
            table: "t_vibecommerce_orders_affiliate_commission_items",
            column: "CommissionId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_affiliate_commission_rules_TargetType~",
            table: "t_vibecommerce_orders_affiliate_commission_rules",
            columns: new[] { "TargetType", "TargetId" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_t_vibecommerce_core_affiliates_t_vibecommerce_core_affiliat~",
            table: "t_vibecommerce_core_affiliates",
            column: "TierId",
            principalTable: "t_vibecommerce_core_affiliate_tiers",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_t_vibecommerce_core_affiliates_t_vibecommerce_core_affiliat~",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_core_affiliate_short_links");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_core_affiliate_tiers");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_orders_affiliate_commission_items");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_orders_affiliate_commission_rules");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_orders_affiliate_commissions_OrderId",
            table: "t_vibecommerce_orders_affiliate_commissions");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_orders_affiliate_commissions_OrderId_Kind",
            table: "t_vibecommerce_orders_affiliate_commissions");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_core_affiliates_TierId",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Affiliates.ClawbackAfterPayout");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Affiliates.TierPeriodDays");

        migrationBuilder.DropColumn(
            name: "Kind",
            table: "t_vibecommerce_orders_affiliate_commissions");

        migrationBuilder.DropColumn(
            name: "IsTierLocked",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.DropColumn(
            name: "TierId",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_affiliate_commissions_OrderId",
            table: "t_vibecommerce_orders_affiliate_commissions",
            column: "OrderId",
            unique: true);
    }
}

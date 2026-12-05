using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261205074737_NopStyleDiscounts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_pricing_cart_rule_usages_CartRuleId",
            table: "t_vibecommerce_pricing_cart_rule_usages");

        migrationBuilder.AddColumn<int>(
            name: "MaxDiscountedQuantity",
            table: "t_vibecommerce_pricing_cart_rules",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "AppliedToSubCategories",
            table: "t_vibecommerce_pricing_cart_rules",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<int>(
            name: "DiscountLimitation",
            table: "t_vibecommerce_pricing_cart_rules",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<decimal>(
            name: "DiscountPercentage",
            table: "t_vibecommerce_pricing_cart_rules",
            type: "numeric",
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<int>(
            name: "DiscountType",
            table: "t_vibecommerce_pricing_cart_rules",
            type: "integer",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.AddColumn<bool>(
            name: "IsCumulative",
            table: "t_vibecommerce_pricing_cart_rules",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<int>(
            name: "LimitationTimes",
            table: "t_vibecommerce_pricing_cart_rules",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<decimal>(
            name: "MinOrderSubTotal",
            table: "t_vibecommerce_pricing_cart_rules",
            type: "numeric",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "UsePercentage",
            table: "t_vibecommerce_pricing_cart_rules",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        // Old cart rules: "by_percent" = percentage, anything else a fixed amount; rules with products become
        // product discounts, the others order-subtotal discounts (they discounted the goods); the per-customer usage limit becomes the limitation.
        migrationBuilder.Sql("""
            UPDATE "t_vibecommerce_pricing_cart_rules" r SET
                "UsePercentage" = r."RuleToApply" = 'by_percent',
                "DiscountPercentage" = CASE WHEN r."RuleToApply" = 'by_percent' THEN LEAST(r."DiscountAmount", 100) ELSE 0 END,
                "DiscountAmount" = CASE WHEN r."RuleToApply" = 'by_percent' THEN 0 ELSE r."DiscountAmount" END,
                "DiscountType" = CASE WHEN EXISTS (SELECT 1 FROM "t_vibecommerce_pricing_cart_rule_products" p WHERE p."CartRuleId" = r."Id") THEN 2 ELSE 20 END,
                "DiscountLimitation" = CASE WHEN COALESCE(r."UsageLimitPerCustomer", 0) > 0 THEN 25 WHEN COALESCE(r."UsageLimitPerCoupon", 0) > 0 THEN 15 ELSE 0 END,
                "LimitationTimes" = COALESCE(NULLIF(r."UsageLimitPerCustomer", 0), NULLIF(r."UsageLimitPerCoupon", 0), 0);
            """);

        migrationBuilder.DropColumn(
            name: "DiscountStep",
            table: "t_vibecommerce_pricing_cart_rules");

        migrationBuilder.DropColumn(
            name: "RuleToApply",
            table: "t_vibecommerce_pricing_cart_rules");

        migrationBuilder.DropColumn(
            name: "UsageLimitPerCoupon",
            table: "t_vibecommerce_pricing_cart_rules");

        migrationBuilder.DropColumn(
            name: "UsageLimitPerCustomer",
            table: "t_vibecommerce_pricing_cart_rules");

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pricing_cart_rule_brands",
            columns: table => new
            {
                CartRuleId = table.Column<long>(type: "bigint", nullable: false),
                BrandId = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pricing_cart_rule_brands", x => new { x.CartRuleId, x.BrandId });
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pricing_cart_rule_brands_t_vibecommerce_cata~",
                    column: x => x.BrandId,
                    principalTable: "t_vibecommerce_catalog_brands",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pricing_cart_rule_brands_t_vibecommerce_pric~",
                    column: x => x.CartRuleId,
                    principalTable: "t_vibecommerce_pricing_cart_rules",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pricing_cart_rule_usages_CartRuleId_UserId",
            table: "t_vibecommerce_pricing_cart_rule_usages",
            columns: new[] { "CartRuleId", "UserId" });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pricing_cart_rule_brands_BrandId",
            table: "t_vibecommerce_pricing_cart_rule_brands",
            column: "BrandId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "t_vibecommerce_pricing_cart_rule_brands");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_pricing_cart_rule_usages_CartRuleId_UserId",
            table: "t_vibecommerce_pricing_cart_rule_usages");

        migrationBuilder.DropColumn(
            name: "AppliedToSubCategories",
            table: "t_vibecommerce_pricing_cart_rules");

        migrationBuilder.DropColumn(
            name: "DiscountLimitation",
            table: "t_vibecommerce_pricing_cart_rules");

        migrationBuilder.DropColumn(
            name: "DiscountPercentage",
            table: "t_vibecommerce_pricing_cart_rules");

        migrationBuilder.DropColumn(
            name: "DiscountType",
            table: "t_vibecommerce_pricing_cart_rules");

        migrationBuilder.DropColumn(
            name: "IsCumulative",
            table: "t_vibecommerce_pricing_cart_rules");

        migrationBuilder.DropColumn(
            name: "LimitationTimes",
            table: "t_vibecommerce_pricing_cart_rules");

        migrationBuilder.DropColumn(
            name: "MinOrderSubTotal",
            table: "t_vibecommerce_pricing_cart_rules");

        migrationBuilder.DropColumn(
            name: "UsePercentage",
            table: "t_vibecommerce_pricing_cart_rules");

        migrationBuilder.DropColumn(
            name: "MaxDiscountedQuantity",
            table: "t_vibecommerce_pricing_cart_rules");

        migrationBuilder.AddColumn<int>(
            name: "UsageLimitPerCustomer",
            table: "t_vibecommerce_pricing_cart_rules",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "DiscountStep",
            table: "t_vibecommerce_pricing_cart_rules",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "RuleToApply",
            table: "t_vibecommerce_pricing_cart_rules",
            type: "character varying(450)",
            maxLength: 450,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "UsageLimitPerCoupon",
            table: "t_vibecommerce_pricing_cart_rules",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pricing_cart_rule_usages_CartRuleId",
            table: "t_vibecommerce_pricing_cart_rule_usages",
            column: "CartRuleId");
    }
}

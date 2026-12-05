using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261205094615_RewardPoints : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "RedeemedRewardPoints",
            table: "t_vibecommerce_orders_orders",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<decimal>(
            name: "RedeemedRewardPointsAmount",
            table: "t_vibecommerce_orders_orders",
            type: "numeric",
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<bool>(
            name: "UseRewardPoints",
            table: "t_vibecommerce_checkouts_checkouts",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pricing_reward_points_histories",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CustomerId = table.Column<long>(type: "bigint", nullable: false),
                Points = table.Column<int>(type: "integer", nullable: false),
                RemainingPoints = table.Column<int>(type: "integer", nullable: false),
                UsedAmount = table.Column<decimal>(type: "numeric", nullable: true),
                Type = table.Column<int>(type: "integer", nullable: false),
                Message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                OrderId = table.Column<long>(type: "bigint", nullable: true),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ActivatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                EndOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedById = table.Column<long>(type: "bigint", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pricing_reward_points_histories", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pricing_reward_points_histories_t_vibecommer~",
                    column: x => x.CreatedById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pricing_reward_points_histories_t_vibecomme~1",
                    column: x => x.CustomerId,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pricing_reward_points_histories_t_vibecomme~2",
                    column: x => x.OrderId,
                    principalTable: "t_vibecommerce_orders_orders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.InsertData(
            table: "t_vibecommerce_core_app_settings",
            columns: new[] { "Id", "IsVisibleInCommonSettingPage", "Module", "Value" },
            values: new object[,]
            {
                { "RewardPoints.ActivationDelay", false, "Pricing", "0" },
                { "RewardPoints.ActivationDelayPeriod", false, "Pricing", "Days" },
                { "RewardPoints.AwardedOrderStatus", false, "Pricing", "70" },
                { "RewardPoints.DisplayHowMuchWillBeEarned", false, "Pricing", "true" },
                { "RewardPoints.Enabled", false, "Pricing", "true" },
                { "RewardPoints.ExchangeRate", false, "Pricing", "1000" },
                { "RewardPoints.MaximumPointsPerOrder", false, "Pricing", "0" },
                { "RewardPoints.MaximumRedeemedPercent", false, "Pricing", "0" },
                { "RewardPoints.MinimumOrderTotal", false, "Pricing", "0" },
                { "RewardPoints.MinimumPointsToUse", false, "Pricing", "0" },
                { "RewardPoints.PageSize", false, "Pricing", "10" },
                { "RewardPoints.PointsForPurchasesAmount", false, "Pricing", "100000" },
                { "RewardPoints.PointsForPurchasesPoints", false, "Pricing", "10" },
                { "RewardPoints.PointsForRegistration", false, "Pricing", "0" },
                { "RewardPoints.PurchasesPointsValidityDays", false, "Pricing", "45" },
                { "RewardPoints.RegistrationPointsValidityDays", false, "Pricing", "30" }
            });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pricing_reward_points_histories_CreatedById",
            table: "t_vibecommerce_pricing_reward_points_histories",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pricing_reward_points_histories_CustomerId_C~",
            table: "t_vibecommerce_pricing_reward_points_histories",
            columns: new[] { "CustomerId", "CreatedOn" });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pricing_reward_points_histories_OrderId",
            table: "t_vibecommerce_pricing_reward_points_histories",
            column: "OrderId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "t_vibecommerce_pricing_reward_points_histories");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "RewardPoints.ActivationDelay");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "RewardPoints.ActivationDelayPeriod");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "RewardPoints.AwardedOrderStatus");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "RewardPoints.DisplayHowMuchWillBeEarned");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "RewardPoints.Enabled");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "RewardPoints.ExchangeRate");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "RewardPoints.MaximumPointsPerOrder");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "RewardPoints.MaximumRedeemedPercent");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "RewardPoints.MinimumOrderTotal");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "RewardPoints.MinimumPointsToUse");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "RewardPoints.PageSize");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "RewardPoints.PointsForPurchasesAmount");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "RewardPoints.PointsForPurchasesPoints");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "RewardPoints.PointsForRegistration");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "RewardPoints.PurchasesPointsValidityDays");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "RewardPoints.RegistrationPointsValidityDays");

        migrationBuilder.DropColumn(
            name: "RedeemedRewardPoints",
            table: "t_vibecommerce_orders_orders");

        migrationBuilder.DropColumn(
            name: "RedeemedRewardPointsAmount",
            table: "t_vibecommerce_orders_orders");

        migrationBuilder.DropColumn(
            name: "UseRewardPoints",
            table: "t_vibecommerce_checkouts_checkouts");
    }
}

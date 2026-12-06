using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261206040339_AffiliateCommissions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "AffiliateAssignedOn",
            table: "t_vibecommerce_core_users",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ApprovedOn",
            table: "t_vibecommerce_core_affiliates",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Channels",
            table: "t_vibecommerce_core_affiliates",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "CommissionRate",
            table: "t_vibecommerce_core_affiliates",
            type: "numeric(5,2)",
            precision: 5,
            scale: 2,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PayoutAccountHolder",
            table: "t_vibecommerce_core_affiliates",
            type: "character varying(450)",
            maxLength: 450,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PayoutAccountNumber",
            table: "t_vibecommerce_core_affiliates",
            type: "character varying(450)",
            maxLength: 450,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PayoutBankName",
            table: "t_vibecommerce_core_affiliates",
            type: "character varying(450)",
            maxLength: 450,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "Status",
            table: "t_vibecommerce_core_affiliates",
            type: "integer",
            nullable: false,
            defaultValue: 20);

        // Inactive affiliates become suspended (30); existing referrals start their attribution window now.
        migrationBuilder.Sql("UPDATE \"t_vibecommerce_core_affiliates\" SET \"Status\" = 30 WHERE NOT \"IsActive\";");
        migrationBuilder.Sql("UPDATE \"t_vibecommerce_core_users\" SET \"AffiliateAssignedOn\" = now() WHERE \"AffiliateId\" IS NOT NULL;");

        migrationBuilder.DropColumn(
            name: "IsActive",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.AddColumn<string>(
            name: "StatusReason",
            table: "t_vibecommerce_core_affiliates",
            type: "character varying(1000)",
            maxLength: 1000,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "TermsAcceptedOn",
            table: "t_vibecommerce_core_affiliates",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<long>(
            name: "UserId",
            table: "t_vibecommerce_core_affiliates",
            type: "bigint",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_core_affiliate_click_stats",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AffiliateId = table.Column<long>(type: "bigint", nullable: false),
                Day = table.Column<DateOnly>(type: "date", nullable: false),
                Source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                Clicks = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_core_affiliate_click_stats", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_core_affiliate_click_stats_t_vibecommerce_co~",
                    column: x => x.AffiliateId,
                    principalTable: "t_vibecommerce_core_affiliates",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_orders_affiliate_payouts",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AffiliateId = table.Column<long>(type: "bigint", nullable: false),
                Amount = table.Column<decimal>(type: "numeric", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                BankName = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                AccountNumber = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                AccountHolder = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                TransactionReference = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                CreatedByStore = table.Column<bool>(type: "boolean", nullable: false),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                PaidOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LatestUpdatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_orders_affiliate_payouts", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_orders_affiliate_payouts_t_vibecommerce_core~",
                    column: x => x.AffiliateId,
                    principalTable: "t_vibecommerce_core_affiliates",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_orders_affiliate_commissions",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AffiliateId = table.Column<long>(type: "bigint", nullable: false),
                OrderId = table.Column<long>(type: "bigint", nullable: false),
                CustomerId = table.Column<long>(type: "bigint", nullable: false),
                BaseAmount = table.Column<decimal>(type: "numeric", nullable: false),
                Rate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                Amount = table.Column<decimal>(type: "numeric", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                EligibleOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ApprovedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                PayoutId = table.Column<long>(type: "bigint", nullable: true),
                IsRejectedByStore = table.Column<bool>(type: "boolean", nullable: false),
                IsAmountAdjusted = table.Column<bool>(type: "boolean", nullable: false),
                Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LatestUpdatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_orders_affiliate_commissions", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_orders_affiliate_commissions_t_vibecommerce_~",
                    column: x => x.AffiliateId,
                    principalTable: "t_vibecommerce_core_affiliates",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_orders_affiliate_commissions_t_vibecommerce~1",
                    column: x => x.CustomerId,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_orders_affiliate_commissions_t_vibecommerce~2",
                    column: x => x.OrderId,
                    principalTable: "t_vibecommerce_orders_orders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_orders_affiliate_commissions_t_vibecommerce~3",
                    column: x => x.PayoutId,
                    principalTable: "t_vibecommerce_orders_affiliate_payouts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.InsertData(
            table: "t_vibecommerce_core_app_settings",
            columns: new[] { "Id", "IsVisibleInCommonSettingPage", "Module", "Value" },
            values: new object[,]
            {
                { "Affiliates.AttributionDays", false, "Core", "30" },
                { "Affiliates.AutoApprove", false, "Core", "false" },
                { "Affiliates.DefaultCommissionRate", false, "Core", "5" },
                { "Affiliates.Enabled", false, "Core", "true" },
                { "Affiliates.FirstOrderOnly", false, "Core", "false" },
                { "Affiliates.HoldDays", false, "Core", "14" },
                { "Affiliates.MinimumPayout", false, "Core", "200000" },
                { "Affiliates.Terms", false, "Core", "" }
            });

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_users",
            keyColumn: "Id",
            keyValue: 2L,
            column: "AffiliateAssignedOn",
            value: null);

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_users",
            keyColumn: "Id",
            keyValue: 10L,
            column: "AffiliateAssignedOn",
            value: null);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_affiliates_Status",
            table: "t_vibecommerce_core_affiliates",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_affiliates_UserId",
            table: "t_vibecommerce_core_affiliates",
            column: "UserId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_affiliate_click_stats_AffiliateId_Day_S~",
            table: "t_vibecommerce_core_affiliate_click_stats",
            columns: new[] { "AffiliateId", "Day", "Source" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_affiliate_click_stats_Day",
            table: "t_vibecommerce_core_affiliate_click_stats",
            column: "Day");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_affiliate_commissions_AffiliateId_Sta~",
            table: "t_vibecommerce_orders_affiliate_commissions",
            columns: new[] { "AffiliateId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_affiliate_commissions_CustomerId",
            table: "t_vibecommerce_orders_affiliate_commissions",
            column: "CustomerId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_affiliate_commissions_OrderId",
            table: "t_vibecommerce_orders_affiliate_commissions",
            column: "OrderId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_affiliate_commissions_PayoutId",
            table: "t_vibecommerce_orders_affiliate_commissions",
            column: "PayoutId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_affiliate_commissions_Status_Eligible~",
            table: "t_vibecommerce_orders_affiliate_commissions",
            columns: new[] { "Status", "EligibleOn" });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_affiliate_payouts_AffiliateId_Status",
            table: "t_vibecommerce_orders_affiliate_payouts",
            columns: new[] { "AffiliateId", "Status" });

        migrationBuilder.AddForeignKey(
            name: "FK_t_vibecommerce_core_affiliates_t_vibecommerce_core_users_Us~",
            table: "t_vibecommerce_core_affiliates",
            column: "UserId",
            principalTable: "t_vibecommerce_core_users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_t_vibecommerce_core_affiliates_t_vibecommerce_core_users_Us~",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_core_affiliate_click_stats");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_orders_affiliate_commissions");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_orders_affiliate_payouts");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_core_affiliates_Status",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_core_affiliates_UserId",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Affiliates.AttributionDays");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Affiliates.AutoApprove");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Affiliates.DefaultCommissionRate");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Affiliates.Enabled");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Affiliates.FirstOrderOnly");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Affiliates.HoldDays");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Affiliates.MinimumPayout");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Affiliates.Terms");

        migrationBuilder.DropColumn(
            name: "AffiliateAssignedOn",
            table: "t_vibecommerce_core_users");

        migrationBuilder.DropColumn(
            name: "ApprovedOn",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.DropColumn(
            name: "Channels",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.DropColumn(
            name: "CommissionRate",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.DropColumn(
            name: "PayoutAccountHolder",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.DropColumn(
            name: "PayoutAccountNumber",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.DropColumn(
            name: "PayoutBankName",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.DropColumn(
            name: "Status",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.DropColumn(
            name: "StatusReason",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.DropColumn(
            name: "TermsAcceptedOn",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.DropColumn(
            name: "UserId",
            table: "t_vibecommerce_core_affiliates");

        migrationBuilder.AddColumn<bool>(
            name: "IsActive",
            table: "t_vibecommerce_core_affiliates",
            type: "boolean",
            nullable: false,
            defaultValue: false);
    }
}

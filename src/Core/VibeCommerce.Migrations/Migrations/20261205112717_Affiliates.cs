using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261205112717_Affiliates : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(
            name: "AffiliateId",
            table: "t_vibecommerce_orders_orders",
            type: "bigint",
            nullable: true);

        migrationBuilder.AddColumn<long>(
            name: "AffiliateId",
            table: "t_vibecommerce_core_users",
            type: "bigint",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_core_affiliates",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AddressId = table.Column<long>(type: "bigint", nullable: false),
                Email = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                Company = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                FriendlyUrlName = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                AdminComment = table.Column<string>(type: "text", nullable: true),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LatestUpdatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_core_affiliates", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_core_affiliates_t_vibecommerce_core_addresse~",
                    column: x => x.AddressId,
                    principalTable: "t_vibecommerce_core_addresses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_users",
            keyColumn: "Id",
            keyValue: 2L,
            column: "AffiliateId",
            value: null);

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_core_users",
            keyColumn: "Id",
            keyValue: 10L,
            column: "AffiliateId",
            value: null);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_orders_AffiliateId",
            table: "t_vibecommerce_orders_orders",
            column: "AffiliateId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_users_AffiliateId",
            table: "t_vibecommerce_core_users",
            column: "AffiliateId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_affiliates_AddressId",
            table: "t_vibecommerce_core_affiliates",
            column: "AddressId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_core_affiliates_FriendlyUrlName",
            table: "t_vibecommerce_core_affiliates",
            column: "FriendlyUrlName",
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_t_vibecommerce_core_users_t_vibecommerce_core_affiliates_Af~",
            table: "t_vibecommerce_core_users",
            column: "AffiliateId",
            principalTable: "t_vibecommerce_core_affiliates",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_t_vibecommerce_orders_orders_t_vibecommerce_core_affiliates~",
            table: "t_vibecommerce_orders_orders",
            column: "AffiliateId",
            principalTable: "t_vibecommerce_core_affiliates",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_t_vibecommerce_core_users_t_vibecommerce_core_affiliates_Af~",
            table: "t_vibecommerce_core_users");

        migrationBuilder.DropForeignKey(
            name: "FK_t_vibecommerce_orders_orders_t_vibecommerce_core_affiliates~",
            table: "t_vibecommerce_orders_orders");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_core_affiliates");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_orders_orders_AffiliateId",
            table: "t_vibecommerce_orders_orders");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_core_users_AffiliateId",
            table: "t_vibecommerce_core_users");

        migrationBuilder.DropColumn(
            name: "AffiliateId",
            table: "t_vibecommerce_orders_orders");

        migrationBuilder.DropColumn(
            name: "AffiliateId",
            table: "t_vibecommerce_core_users");
    }
}

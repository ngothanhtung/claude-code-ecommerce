using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261220102923_AddPosRestaurant : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "TabAllocations",
            table: "t_vibecommerce_pos_sales",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<long>(
            name: "TabId",
            table: "t_vibecommerce_pos_sales",
            type: "bigint",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "Template",
            table: "t_vibecommerce_pos_registers",
            type: "integer",
            nullable: false,
            // Existing registers are retail.
            defaultValue: 1);

        migrationBuilder.AddColumn<decimal>(
            name: "ServiceChargeAmount",
            table: "t_vibecommerce_orders_orders",
            type: "numeric",
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_kitchen_stations",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                DisplayOrder = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_kitchen_stations", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_modifier_groups",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                MinSelect = table.Column<int>(type: "integer", nullable: false),
                MaxSelect = table.Column<int>(type: "integer", nullable: false),
                DisplayOrder = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_modifier_groups", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_table_areas",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                RegisterId = table.Column<long>(type: "bigint", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                DisplayOrder = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_table_areas", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_table_areas_t_vibecommerce_pos_registers~",
                    column: x => x.RegisterId,
                    principalTable: "t_vibecommerce_pos_registers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_kitchen_station_categories",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                StationId = table.Column<long>(type: "bigint", nullable: false),
                CategoryId = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_kitchen_station_categories", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_kitchen_station_categories_t_vibecommerc~",
                    column: x => x.CategoryId,
                    principalTable: "t_vibecommerce_catalog_categories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_kitchen_station_categories_t_vibecommer~1",
                    column: x => x.StationId,
                    principalTable: "t_vibecommerce_pos_kitchen_stations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_modifier_group_categories",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                GroupId = table.Column<long>(type: "bigint", nullable: false),
                CategoryId = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_modifier_group_categories", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_modifier_group_categories_t_vibecommerce~",
                    column: x => x.CategoryId,
                    principalTable: "t_vibecommerce_catalog_categories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_modifier_group_categories_t_vibecommerc~1",
                    column: x => x.GroupId,
                    principalTable: "t_vibecommerce_pos_modifier_groups",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_modifier_group_products",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                GroupId = table.Column<long>(type: "bigint", nullable: false),
                ProductId = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_modifier_group_products", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_modifier_group_products_t_vibecommerce_c~",
                    column: x => x.ProductId,
                    principalTable: "t_vibecommerce_catalog_products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_modifier_group_products_t_vibecommerce_p~",
                    column: x => x.GroupId,
                    principalTable: "t_vibecommerce_pos_modifier_groups",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_modifier_options",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                GroupId = table.Column<long>(type: "bigint", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                ProductId = table.Column<long>(type: "bigint", nullable: true),
                DisplayOrder = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_modifier_options", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_modifier_options_t_vibecommerce_catalog_~",
                    column: x => x.ProductId,
                    principalTable: "t_vibecommerce_catalog_products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_modifier_options_t_vibecommerce_pos_modi~",
                    column: x => x.GroupId,
                    principalTable: "t_vibecommerce_pos_modifier_groups",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_tables",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                RegisterId = table.Column<long>(type: "bigint", nullable: false),
                AreaId = table.Column<long>(type: "bigint", nullable: true),
                Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                Seats = table.Column<int>(type: "integer", nullable: false),
                DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_tables", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_tables_t_vibecommerce_pos_registers_Regi~",
                    column: x => x.RegisterId,
                    principalTable: "t_vibecommerce_pos_registers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_tables_t_vibecommerce_pos_table_areas_Ar~",
                    column: x => x.AreaId,
                    principalTable: "t_vibecommerce_pos_table_areas",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_tabs",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                RegisterId = table.Column<long>(type: "bigint", nullable: false),
                Type = table.Column<int>(type: "integer", nullable: false),
                TableId = table.Column<long>(type: "bigint", nullable: true),
                Guests = table.Column<int>(type: "integer", nullable: false),
                CustomerId = table.Column<long>(type: "bigint", nullable: true),
                ContactName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                ContactPhone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                DeliveryAddress = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                Status = table.Column<int>(type: "integer", nullable: false),
                OpenedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                OpenedById = table.Column<long>(type: "bigint", nullable: false),
                ClosedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ClosedById = table.Column<long>(type: "bigint", nullable: true),
                CancelReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                MergedIntoTabId = table.Column<long>(type: "bigint", nullable: true),
                BillPrintedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LatestUpdatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_tabs", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_tabs_t_vibecommerce_core_users_ClosedById",
                    column: x => x.ClosedById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_tabs_t_vibecommerce_core_users_CustomerId",
                    column: x => x.CustomerId,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_tabs_t_vibecommerce_core_users_OpenedById",
                    column: x => x.OpenedById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_tabs_t_vibecommerce_pos_registers_Regist~",
                    column: x => x.RegisterId,
                    principalTable: "t_vibecommerce_pos_registers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_tabs_t_vibecommerce_pos_tables_TableId",
                    column: x => x.TableId,
                    principalTable: "t_vibecommerce_pos_tables",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_tabs_t_vibecommerce_pos_tabs_MergedIntoT~",
                    column: x => x.MergedIntoTabId,
                    principalTable: "t_vibecommerce_pos_tabs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_kitchen_tickets",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                RegisterId = table.Column<long>(type: "bigint", nullable: false),
                TabId = table.Column<long>(type: "bigint", nullable: false),
                StationId = table.Column<long>(type: "bigint", nullable: true),
                Kind = table.Column<int>(type: "integer", nullable: false),
                TabLabel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                BatchId = table.Column<Guid>(type: "uuid", nullable: true),
                Items = table.Column<string>(type: "text", nullable: false),
                Note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedById = table.Column<long>(type: "bigint", nullable: false),
                DeviceId = table.Column<long>(type: "bigint", nullable: false),
                PrintCount = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_kitchen_tickets", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_kitchen_tickets_t_vibecommerce_core_user~",
                    column: x => x.CreatedById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_kitchen_tickets_t_vibecommerce_pos_kitch~",
                    column: x => x.StationId,
                    principalTable: "t_vibecommerce_pos_kitchen_stations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_kitchen_tickets_t_vibecommerce_pos_regis~",
                    column: x => x.RegisterId,
                    principalTable: "t_vibecommerce_pos_registers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_kitchen_tickets_t_vibecommerce_pos_tabs_~",
                    column: x => x.TabId,
                    principalTable: "t_vibecommerce_pos_tabs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_tab_lines",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                TabId = table.Column<long>(type: "bigint", nullable: false),
                ProductId = table.Column<long>(type: "bigint", nullable: false),
                Name = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                Quantity = table.Column<int>(type: "integer", nullable: false),
                UnitPrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                VoidedQuantity = table.Column<int>(type: "integer", nullable: false),
                PaidQuantity = table.Column<int>(type: "integer", nullable: false),
                Note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                Options = table.Column<string>(type: "text", nullable: true),
                StationId = table.Column<long>(type: "bigint", nullable: true),
                BatchId = table.Column<Guid>(type: "uuid", nullable: false),
                SentOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                SentById = table.Column<long>(type: "bigint", nullable: false),
                VoidReason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_tab_lines", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_tab_lines_t_vibecommerce_catalog_product~",
                    column: x => x.ProductId,
                    principalTable: "t_vibecommerce_catalog_products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_tab_lines_t_vibecommerce_core_users_Sent~",
                    column: x => x.SentById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_tab_lines_t_vibecommerce_pos_kitchen_sta~",
                    column: x => x.StationId,
                    principalTable: "t_vibecommerce_pos_kitchen_stations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_tab_lines_t_vibecommerce_pos_tabs_TabId",
                    column: x => x.TabId,
                    principalTable: "t_vibecommerce_pos_tabs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_sales_TabId",
            table: "t_vibecommerce_pos_sales",
            column: "TabId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_kitchen_station_categories_CategoryId",
            table: "t_vibecommerce_pos_kitchen_station_categories",
            column: "CategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_kitchen_station_categories_StationId_Cat~",
            table: "t_vibecommerce_pos_kitchen_station_categories",
            columns: new[] { "StationId", "CategoryId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_kitchen_tickets_CreatedById",
            table: "t_vibecommerce_pos_kitchen_tickets",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_kitchen_tickets_RegisterId",
            table: "t_vibecommerce_pos_kitchen_tickets",
            column: "RegisterId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_kitchen_tickets_StationId",
            table: "t_vibecommerce_pos_kitchen_tickets",
            column: "StationId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_kitchen_tickets_TabId",
            table: "t_vibecommerce_pos_kitchen_tickets",
            column: "TabId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_modifier_group_categories_CategoryId",
            table: "t_vibecommerce_pos_modifier_group_categories",
            column: "CategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_modifier_group_categories_GroupId_Catego~",
            table: "t_vibecommerce_pos_modifier_group_categories",
            columns: new[] { "GroupId", "CategoryId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_modifier_group_products_GroupId_ProductId",
            table: "t_vibecommerce_pos_modifier_group_products",
            columns: new[] { "GroupId", "ProductId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_modifier_group_products_ProductId",
            table: "t_vibecommerce_pos_modifier_group_products",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_modifier_options_GroupId",
            table: "t_vibecommerce_pos_modifier_options",
            column: "GroupId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_modifier_options_ProductId",
            table: "t_vibecommerce_pos_modifier_options",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_tab_lines_ProductId",
            table: "t_vibecommerce_pos_tab_lines",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_tab_lines_SentById",
            table: "t_vibecommerce_pos_tab_lines",
            column: "SentById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_tab_lines_StationId",
            table: "t_vibecommerce_pos_tab_lines",
            column: "StationId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_tab_lines_TabId_BatchId",
            table: "t_vibecommerce_pos_tab_lines",
            columns: new[] { "TabId", "BatchId" });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_table_areas_RegisterId",
            table: "t_vibecommerce_pos_table_areas",
            column: "RegisterId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_tables_AreaId",
            table: "t_vibecommerce_pos_tables",
            column: "AreaId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_tables_RegisterId",
            table: "t_vibecommerce_pos_tables",
            column: "RegisterId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_tabs_ClosedById",
            table: "t_vibecommerce_pos_tabs",
            column: "ClosedById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_tabs_CustomerId",
            table: "t_vibecommerce_pos_tabs",
            column: "CustomerId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_tabs_MergedIntoTabId",
            table: "t_vibecommerce_pos_tabs",
            column: "MergedIntoTabId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_tabs_OpenedById",
            table: "t_vibecommerce_pos_tabs",
            column: "OpenedById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_tabs_RegisterId_Status",
            table: "t_vibecommerce_pos_tabs",
            columns: new[] { "RegisterId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_tabs_TableId",
            table: "t_vibecommerce_pos_tabs",
            column: "TableId",
            unique: true,
            filter: "\"Status\" = 1");

        migrationBuilder.AddForeignKey(
            name: "FK_t_vibecommerce_pos_sales_t_vibecommerce_pos_tabs_TabId",
            table: "t_vibecommerce_pos_sales",
            column: "TabId",
            principalTable: "t_vibecommerce_pos_tabs",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_t_vibecommerce_pos_sales_t_vibecommerce_pos_tabs_TabId",
            table: "t_vibecommerce_pos_sales");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_kitchen_station_categories");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_kitchen_tickets");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_modifier_group_categories");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_modifier_group_products");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_modifier_options");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_tab_lines");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_modifier_groups");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_kitchen_stations");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_tabs");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_tables");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_table_areas");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_pos_sales_TabId",
            table: "t_vibecommerce_pos_sales");

        migrationBuilder.DropColumn(
            name: "TabAllocations",
            table: "t_vibecommerce_pos_sales");

        migrationBuilder.DropColumn(
            name: "TabId",
            table: "t_vibecommerce_pos_sales");

        migrationBuilder.DropColumn(
            name: "Template",
            table: "t_vibecommerce_pos_registers");

        migrationBuilder.DropColumn(
            name: "ServiceChargeAmount",
            table: "t_vibecommerce_orders_orders");
    }
}

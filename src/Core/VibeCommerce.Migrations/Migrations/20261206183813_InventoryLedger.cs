using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261206183813_InventoryLedger : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "t_vibecommerce_inventory_stock_histories");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_inventory_stocks_WarehouseId",
            table: "t_vibecommerce_inventory_stocks");

        migrationBuilder.AddColumn<string>(
            name: "Code",
            table: "t_vibecommerce_inventory_warehouses",
            type: "character varying(50)",
            maxLength: 50,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsActive",
            table: "t_vibecommerce_inventory_warehouses",
            type: "boolean",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<int>(
            name: "Priority",
            table: "t_vibecommerce_inventory_warehouses",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<decimal>(
            name: "AverageCost",
            table: "t_vibecommerce_inventory_stocks",
            type: "numeric(18,4)",
            precision: 18,
            scale: 4,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<int>(
            name: "MinQuantity",
            table: "t_vibecommerce_inventory_stocks",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_inventory_product_components",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ProductId = table.Column<long>(type: "bigint", nullable: false),
                ComponentId = table.Column<long>(type: "bigint", nullable: false),
                Quantity = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_inventory_product_components", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_product_components_t_vibecommerce_~",
                    column: x => x.ComponentId,
                    principalTable: "t_vibecommerce_catalog_products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_product_components_t_vibecommerce~1",
                    column: x => x.ProductId,
                    principalTable: "t_vibecommerce_catalog_products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_inventory_stock_counts",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                WarehouseId = table.Column<long>(type: "bigint", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                Note = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                CreatedById = table.Column<long>(type: "bigint", nullable: false),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LatestUpdatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CompletedById = table.Column<long>(type: "bigint", nullable: true),
                CompletedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_inventory_stock_counts", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_counts_t_vibecommerce_core_u~",
                    column: x => x.CompletedById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_counts_t_vibecommerce_core_~1",
                    column: x => x.CreatedById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_counts_t_vibecommerce_invent~",
                    column: x => x.WarehouseId,
                    principalTable: "t_vibecommerce_inventory_warehouses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_inventory_stock_movements",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                WarehouseId = table.Column<long>(type: "bigint", nullable: false),
                ProductId = table.Column<long>(type: "bigint", nullable: false),
                Type = table.Column<int>(type: "integer", nullable: false),
                IsReversal = table.Column<bool>(type: "boolean", nullable: false),
                Quantity = table.Column<int>(type: "integer", nullable: false),
                ReservedChange = table.Column<int>(type: "integer", nullable: false),
                QuantityAfter = table.Column<int>(type: "integer", nullable: false),
                ReservedAfter = table.Column<int>(type: "integer", nullable: false),
                UnitCost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                Value = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                AverageCostAfter = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                SourceType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                SourceId = table.Column<long>(type: "bigint", nullable: true),
                SourceNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                OrderId = table.Column<long>(type: "bigint", nullable: true),
                OrderItemId = table.Column<long>(type: "bigint", nullable: true),
                BundleProductId = table.Column<long>(type: "bigint", nullable: true),
                CreatedById = table.Column<long>(type: "bigint", nullable: true),
                Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_inventory_stock_movements", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_movements_t_vibecommerce_cat~",
                    column: x => x.ProductId,
                    principalTable: "t_vibecommerce_catalog_products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_movements_t_vibecommerce_cor~",
                    column: x => x.CreatedById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_movements_t_vibecommerce_inv~",
                    column: x => x.WarehouseId,
                    principalTable: "t_vibecommerce_inventory_warehouses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_inventory_stock_reservations",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrderId = table.Column<long>(type: "bigint", nullable: false),
                OrderItemId = table.Column<long>(type: "bigint", nullable: false),
                ProductId = table.Column<long>(type: "bigint", nullable: false),
                BundleProductId = table.Column<long>(type: "bigint", nullable: true),
                UnitsPerItem = table.Column<int>(type: "integer", nullable: false),
                WarehouseId = table.Column<long>(type: "bigint", nullable: false),
                Quantity = table.Column<int>(type: "integer", nullable: false),
                IssuedQuantity = table.Column<int>(type: "integer", nullable: false),
                ReturnedQuantity = table.Column<int>(type: "integer", nullable: false),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LatestUpdatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_inventory_stock_reservations", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_reservations_t_vibecommerce_~",
                    column: x => x.OrderId,
                    principalTable: "t_vibecommerce_orders_orders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_reservations_t_vibecommerce~1",
                    column: x => x.OrderItemId,
                    principalTable: "t_vibecommerce_orders_order_items",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_reservations_t_vibecommerce~2",
                    column: x => x.ProductId,
                    principalTable: "t_vibecommerce_catalog_products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_reservations_t_vibecommerce~3",
                    column: x => x.WarehouseId,
                    principalTable: "t_vibecommerce_inventory_warehouses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_inventory_suppliers",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                Name = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                TaxCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                ContactName = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                Phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                Email = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                Address = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                Note = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_inventory_suppliers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_inventory_stock_count_items",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                StockCountId = table.Column<long>(type: "bigint", nullable: false),
                ProductId = table.Column<long>(type: "bigint", nullable: false),
                SystemQuantity = table.Column<int>(type: "integer", nullable: false),
                CountedQuantity = table.Column<int>(type: "integer", nullable: true),
                UnitCost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_inventory_stock_count_items", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_count_items_t_vibecommerce_c~",
                    column: x => x.ProductId,
                    principalTable: "t_vibecommerce_catalog_products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_count_items_t_vibecommerce_i~",
                    column: x => x.StockCountId,
                    principalTable: "t_vibecommerce_inventory_stock_counts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_inventory_stock_documents",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                Type = table.Column<int>(type: "integer", nullable: false),
                Reason = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                WarehouseId = table.Column<long>(type: "bigint", nullable: false),
                ToWarehouseId = table.Column<long>(type: "bigint", nullable: true),
                SupplierId = table.Column<long>(type: "bigint", nullable: true),
                DocumentDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                Note = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                CreatedById = table.Column<long>(type: "bigint", nullable: false),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LatestUpdatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ApprovedById = table.Column<long>(type: "bigint", nullable: true),
                ApprovedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ReceivedById = table.Column<long>(type: "bigint", nullable: true),
                ReceivedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CancelledById = table.Column<long>(type: "bigint", nullable: true),
                CancelledOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CancelReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_inventory_stock_documents", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_documents_t_vibecommerce_cor~",
                    column: x => x.ApprovedById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_documents_t_vibecommerce_co~1",
                    column: x => x.CancelledById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_documents_t_vibecommerce_co~2",
                    column: x => x.CreatedById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_documents_t_vibecommerce_co~3",
                    column: x => x.ReceivedById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_documents_t_vibecommerce_inv~",
                    column: x => x.SupplierId,
                    principalTable: "t_vibecommerce_inventory_suppliers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_documents_t_vibecommerce_in~1",
                    column: x => x.ToWarehouseId,
                    principalTable: "t_vibecommerce_inventory_warehouses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_documents_t_vibecommerce_in~2",
                    column: x => x.WarehouseId,
                    principalTable: "t_vibecommerce_inventory_warehouses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_inventory_stock_document_items",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                StockDocumentId = table.Column<long>(type: "bigint", nullable: false),
                ProductId = table.Column<long>(type: "bigint", nullable: false),
                Quantity = table.Column<int>(type: "integer", nullable: false),
                UnitCost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_inventory_stock_document_items", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_document_items_t_vibecommerc~",
                    column: x => x.ProductId,
                    principalTable: "t_vibecommerce_catalog_products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_document_items_t_vibecommer~1",
                    column: x => x.StockDocumentId,
                    principalTable: "t_vibecommerce_inventory_stock_documents",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_inventory_warehouses",
            keyColumn: "Id",
            keyValue: 1L,
            columns: new[] { "Code", "IsActive", "Priority" },
            values: new object[] { null, true, 0 });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stocks_WarehouseId_ProductId",
            table: "t_vibecommerce_inventory_stocks",
            columns: new[] { "WarehouseId", "ProductId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_product_components_ComponentId",
            table: "t_vibecommerce_inventory_product_components",
            column: "ComponentId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_product_components_ProductId_Compo~",
            table: "t_vibecommerce_inventory_product_components",
            columns: new[] { "ProductId", "ComponentId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_count_items_ProductId",
            table: "t_vibecommerce_inventory_stock_count_items",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_count_items_StockCountId_Pro~",
            table: "t_vibecommerce_inventory_stock_count_items",
            columns: new[] { "StockCountId", "ProductId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_counts_CompletedById",
            table: "t_vibecommerce_inventory_stock_counts",
            column: "CompletedById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_counts_CreatedById",
            table: "t_vibecommerce_inventory_stock_counts",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_counts_Number",
            table: "t_vibecommerce_inventory_stock_counts",
            column: "Number",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_counts_WarehouseId",
            table: "t_vibecommerce_inventory_stock_counts",
            column: "WarehouseId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_document_items_ProductId",
            table: "t_vibecommerce_inventory_stock_document_items",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_document_items_StockDocument~",
            table: "t_vibecommerce_inventory_stock_document_items",
            column: "StockDocumentId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_documents_ApprovedById",
            table: "t_vibecommerce_inventory_stock_documents",
            column: "ApprovedById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_documents_CancelledById",
            table: "t_vibecommerce_inventory_stock_documents",
            column: "CancelledById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_documents_CreatedById",
            table: "t_vibecommerce_inventory_stock_documents",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_documents_DocumentDate",
            table: "t_vibecommerce_inventory_stock_documents",
            column: "DocumentDate");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_documents_Number",
            table: "t_vibecommerce_inventory_stock_documents",
            column: "Number",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_documents_ReceivedById",
            table: "t_vibecommerce_inventory_stock_documents",
            column: "ReceivedById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_documents_SupplierId",
            table: "t_vibecommerce_inventory_stock_documents",
            column: "SupplierId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_documents_ToWarehouseId",
            table: "t_vibecommerce_inventory_stock_documents",
            column: "ToWarehouseId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_documents_Type_Status",
            table: "t_vibecommerce_inventory_stock_documents",
            columns: new[] { "Type", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_documents_WarehouseId",
            table: "t_vibecommerce_inventory_stock_documents",
            column: "WarehouseId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_movements_CreatedById",
            table: "t_vibecommerce_inventory_stock_movements",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_movements_CreatedOn",
            table: "t_vibecommerce_inventory_stock_movements",
            column: "CreatedOn");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_movements_OrderId",
            table: "t_vibecommerce_inventory_stock_movements",
            column: "OrderId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_movements_ProductId_Warehous~",
            table: "t_vibecommerce_inventory_stock_movements",
            columns: new[] { "ProductId", "WarehouseId", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_movements_SourceType_SourceId",
            table: "t_vibecommerce_inventory_stock_movements",
            columns: new[] { "SourceType", "SourceId" });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_movements_WarehouseId",
            table: "t_vibecommerce_inventory_stock_movements",
            column: "WarehouseId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_reservations_OrderId",
            table: "t_vibecommerce_inventory_stock_reservations",
            column: "OrderId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_reservations_OrderItemId_Pro~",
            table: "t_vibecommerce_inventory_stock_reservations",
            columns: new[] { "OrderItemId", "ProductId", "WarehouseId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_reservations_ProductId_Wareh~",
            table: "t_vibecommerce_inventory_stock_reservations",
            columns: new[] { "ProductId", "WarehouseId" });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_reservations_WarehouseId",
            table: "t_vibecommerce_inventory_stock_reservations",
            column: "WarehouseId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_suppliers_Code",
            table: "t_vibecommerce_inventory_suppliers",
            column: "Code",
            unique: true,
            filter: "\"Code\" IS NOT NULL");

        // Existing warehouses keep their order; the stock on hand becomes the opening balance of the ledger
        // (cost unknown: 0). Reservations of open orders are added by the migrator (OrderStockSeed).
        migrationBuilder.Sql("UPDATE \"t_vibecommerce_inventory_warehouses\" SET \"Priority\" = \"Id\";");
        migrationBuilder.Sql("UPDATE \"t_vibecommerce_inventory_stocks\" SET \"ReservedQuantity\" = 0;");
        migrationBuilder.Sql(@"INSERT INTO ""t_vibecommerce_inventory_stock_movements""
            (""CreatedOn"", ""WarehouseId"", ""ProductId"", ""Type"", ""IsReversal"", ""Quantity"", ""ReservedChange"", ""QuantityAfter"", ""ReservedAfter"",
             ""UnitCost"", ""Value"", ""AverageCostAfter"", ""SourceType"", ""SourceNumber"", ""Note"")
            SELECT now(), ""WarehouseId"", ""ProductId"", 1, FALSE, ""Quantity"", 0, ""Quantity"", 0, 0, 0, 0, 'system', 'Số dư đầu kỳ', 'Số dư đầu kỳ khi bắt đầu sổ kho'
            FROM ""t_vibecommerce_inventory_stocks"" WHERE ""Quantity"" <> 0;");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "t_vibecommerce_inventory_product_components");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_inventory_stock_count_items");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_inventory_stock_document_items");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_inventory_stock_movements");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_inventory_stock_reservations");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_inventory_stock_counts");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_inventory_stock_documents");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_inventory_suppliers");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_inventory_stocks_WarehouseId_ProductId",
            table: "t_vibecommerce_inventory_stocks");

        migrationBuilder.DropColumn(
            name: "Code",
            table: "t_vibecommerce_inventory_warehouses");

        migrationBuilder.DropColumn(
            name: "IsActive",
            table: "t_vibecommerce_inventory_warehouses");

        migrationBuilder.DropColumn(
            name: "Priority",
            table: "t_vibecommerce_inventory_warehouses");

        migrationBuilder.DropColumn(
            name: "AverageCost",
            table: "t_vibecommerce_inventory_stocks");

        migrationBuilder.DropColumn(
            name: "MinQuantity",
            table: "t_vibecommerce_inventory_stocks");

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_inventory_stock_histories",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CreatedById = table.Column<long>(type: "bigint", nullable: false),
                ProductId = table.Column<long>(type: "bigint", nullable: false),
                WarehouseId = table.Column<long>(type: "bigint", nullable: false),
                AdjustedQuantity = table.Column<long>(type: "bigint", nullable: false),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_inventory_stock_histories", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_histories_t_vibecommerce_cat~",
                    column: x => x.ProductId,
                    principalTable: "t_vibecommerce_catalog_products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_histories_t_vibecommerce_cor~",
                    column: x => x.CreatedById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_inventory_stock_histories_t_vibecommerce_inv~",
                    column: x => x.WarehouseId,
                    principalTable: "t_vibecommerce_inventory_warehouses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stocks_WarehouseId",
            table: "t_vibecommerce_inventory_stocks",
            column: "WarehouseId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_histories_CreatedById",
            table: "t_vibecommerce_inventory_stock_histories",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_histories_ProductId",
            table: "t_vibecommerce_inventory_stock_histories",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_inventory_stock_histories_WarehouseId",
            table: "t_vibecommerce_inventory_stock_histories",
            column: "WarehouseId");
    }
}

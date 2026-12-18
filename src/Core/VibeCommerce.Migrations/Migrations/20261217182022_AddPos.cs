using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261217182022_AddPos : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "SalesChannel",
            table: "t_vibecommerce_orders_orders",
            type: "integer",
            nullable: false,
            // Every existing order was placed online (SalesChannel.Online = 1).
            defaultValue: 1);

        migrationBuilder.AddColumn<long>(
            name: "StockWarehouseId",
            table: "t_vibecommerce_orders_orders",
            type: "bigint",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_registers",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                WarehouseId = table.Column<long>(type: "bigint", nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LatestUpdatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_registers", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_registers_t_vibecommerce_inventory_wareh~",
                    column: x => x.WarehouseId,
                    principalTable: "t_vibecommerce_inventory_warehouses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_devices",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                RegisterId = table.Column<long>(type: "bigint", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                SecretHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                PairedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                PairedById = table.Column<long>(type: "bigint", nullable: false),
                LastSeenOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LastSeenIp = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                RevokedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                RevokedById = table.Column<long>(type: "bigint", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_devices", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_devices_t_vibecommerce_core_users_Paired~",
                    column: x => x.PairedById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_devices_t_vibecommerce_core_users_Revoke~",
                    column: x => x.RevokedById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_devices_t_vibecommerce_pos_registers_Reg~",
                    column: x => x.RegisterId,
                    principalTable: "t_vibecommerce_pos_registers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_pairing_codes",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                RegisterId = table.Column<long>(type: "bigint", nullable: false),
                CodeHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedById = table.Column<long>(type: "bigint", nullable: false),
                ExpiresOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UsedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                DeviceId = table.Column<long>(type: "bigint", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_pairing_codes", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_pairing_codes_t_vibecommerce_core_users_~",
                    column: x => x.CreatedById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_pairing_codes_t_vibecommerce_pos_registe~",
                    column: x => x.RegisterId,
                    principalTable: "t_vibecommerce_pos_registers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_shifts",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                RegisterId = table.Column<long>(type: "bigint", nullable: false),
                CashierId = table.Column<long>(type: "bigint", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                OpenedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                OpeningCash = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                ClosedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ClosedById = table.Column<long>(type: "bigint", nullable: true),
                ExpectedCash = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                CountedCash = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                Difference = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                CloseNote = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_shifts", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_shifts_t_vibecommerce_core_users_Cashier~",
                    column: x => x.CashierId,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_shifts_t_vibecommerce_core_users_ClosedB~",
                    column: x => x.ClosedById,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_shifts_t_vibecommerce_pos_registers_Regi~",
                    column: x => x.RegisterId,
                    principalTable: "t_vibecommerce_pos_registers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_cash_movements",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ShiftId = table.Column<long>(type: "bigint", nullable: false),
                Type = table.Column<int>(type: "integer", nullable: false),
                Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                UserId = table.Column<long>(type: "bigint", nullable: false),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_cash_movements", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_cash_movements_t_vibecommerce_core_users~",
                    column: x => x.UserId,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_cash_movements_t_vibecommerce_pos_shifts~",
                    column: x => x.ShiftId,
                    principalTable: "t_vibecommerce_pos_shifts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_pos_sales",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrderId = table.Column<long>(type: "bigint", nullable: false),
                RegisterId = table.Column<long>(type: "bigint", nullable: false),
                ShiftId = table.Column<long>(type: "bigint", nullable: false),
                DeviceId = table.Column<long>(type: "bigint", nullable: false),
                CashierId = table.Column<long>(type: "bigint", nullable: false),
                ClientSaleId = table.Column<Guid>(type: "uuid", nullable: false),
                RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Tendered = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                Change = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                PrintCount = table.Column<int>(type: "integer", nullable: false),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_pos_sales", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_sales_t_vibecommerce_core_users_CashierId",
                    column: x => x.CashierId,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_sales_t_vibecommerce_orders_orders_Order~",
                    column: x => x.OrderId,
                    principalTable: "t_vibecommerce_orders_orders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_sales_t_vibecommerce_pos_devices_DeviceId",
                    column: x => x.DeviceId,
                    principalTable: "t_vibecommerce_pos_devices",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_sales_t_vibecommerce_pos_registers_Regis~",
                    column: x => x.RegisterId,
                    principalTable: "t_vibecommerce_pos_registers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_pos_sales_t_vibecommerce_pos_shifts_ShiftId",
                    column: x => x.ShiftId,
                    principalTable: "t_vibecommerce_pos_shifts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_orders_SalesChannel",
            table: "t_vibecommerce_orders_orders",
            column: "SalesChannel");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_orders_StockWarehouseId",
            table: "t_vibecommerce_orders_orders",
            column: "StockWarehouseId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_cash_movements_ShiftId",
            table: "t_vibecommerce_pos_cash_movements",
            column: "ShiftId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_cash_movements_UserId",
            table: "t_vibecommerce_pos_cash_movements",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_devices_PairedById",
            table: "t_vibecommerce_pos_devices",
            column: "PairedById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_devices_RegisterId",
            table: "t_vibecommerce_pos_devices",
            column: "RegisterId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_devices_RevokedById",
            table: "t_vibecommerce_pos_devices",
            column: "RevokedById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_pairing_codes_CodeHash",
            table: "t_vibecommerce_pos_pairing_codes",
            column: "CodeHash");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_pairing_codes_CreatedById",
            table: "t_vibecommerce_pos_pairing_codes",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_pairing_codes_RegisterId",
            table: "t_vibecommerce_pos_pairing_codes",
            column: "RegisterId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_registers_Code",
            table: "t_vibecommerce_pos_registers",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_registers_WarehouseId",
            table: "t_vibecommerce_pos_registers",
            column: "WarehouseId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_sales_CashierId",
            table: "t_vibecommerce_pos_sales",
            column: "CashierId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_sales_DeviceId",
            table: "t_vibecommerce_pos_sales",
            column: "DeviceId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_sales_OrderId",
            table: "t_vibecommerce_pos_sales",
            column: "OrderId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_sales_RegisterId_ClientSaleId",
            table: "t_vibecommerce_pos_sales",
            columns: new[] { "RegisterId", "ClientSaleId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_sales_ShiftId",
            table: "t_vibecommerce_pos_sales",
            column: "ShiftId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_shifts_CashierId",
            table: "t_vibecommerce_pos_shifts",
            column: "CashierId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_shifts_ClosedById",
            table: "t_vibecommerce_pos_shifts",
            column: "ClosedById");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_shifts_OpenedOn",
            table: "t_vibecommerce_pos_shifts",
            column: "OpenedOn");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_shifts_RegisterId",
            table: "t_vibecommerce_pos_shifts",
            column: "RegisterId",
            unique: true,
            filter: "\"Status\" = 1");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_pos_shifts_RegisterId_OpenedOn",
            table: "t_vibecommerce_pos_shifts",
            columns: new[] { "RegisterId", "OpenedOn" });

        migrationBuilder.AddForeignKey(
            name: "FK_t_vibecommerce_orders_orders_t_vibecommerce_inventory_wareh~",
            table: "t_vibecommerce_orders_orders",
            column: "StockWarehouseId",
            principalTable: "t_vibecommerce_inventory_warehouses",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_t_vibecommerce_orders_orders_t_vibecommerce_inventory_wareh~",
            table: "t_vibecommerce_orders_orders");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_cash_movements");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_pairing_codes");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_sales");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_devices");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_shifts");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_pos_registers");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_orders_orders_SalesChannel",
            table: "t_vibecommerce_orders_orders");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_orders_orders_StockWarehouseId",
            table: "t_vibecommerce_orders_orders");

        migrationBuilder.DropColumn(
            name: "SalesChannel",
            table: "t_vibecommerce_orders_orders");

        migrationBuilder.DropColumn(
            name: "StockWarehouseId",
            table: "t_vibecommerce_orders_orders");
    }
}

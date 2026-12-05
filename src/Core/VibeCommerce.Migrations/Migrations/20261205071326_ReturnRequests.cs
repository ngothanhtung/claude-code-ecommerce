using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261205071326_ReturnRequests : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "t_vibecommerce_orders_return_request_actions",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                DisplayOrder = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_orders_return_request_actions", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_orders_return_request_reasons",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                DisplayOrder = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_orders_return_request_reasons", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_orders_return_requests",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CustomNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                OrderId = table.Column<long>(type: "bigint", nullable: false),
                OrderItemId = table.Column<long>(type: "bigint", nullable: false),
                CustomerId = table.Column<long>(type: "bigint", nullable: false),
                Quantity = table.Column<int>(type: "integer", nullable: false),
                ReturnedQuantity = table.Column<int>(type: "integer", nullable: false),
                ReasonForReturn = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                RequestedAction = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                CustomerComments = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                StaffNotes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                Status = table.Column<int>(type: "integer", nullable: false),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LatestUpdatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_orders_return_requests", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_orders_return_requests_t_vibecommerce_core_u~",
                    column: x => x.CustomerId,
                    principalTable: "t_vibecommerce_core_users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_orders_return_requests_t_vibecommerce_orders~",
                    column: x => x.OrderId,
                    principalTable: "t_vibecommerce_orders_orders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_orders_return_requests_t_vibecommerce_order~1",
                    column: x => x.OrderItemId,
                    principalTable: "t_vibecommerce_orders_order_items",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.InsertData(
            table: "t_vibecommerce_core_app_settings",
            columns: new[] { "Id", "IsVisibleInCommonSettingPage", "Module", "Value" },
            values: new object[,]
            {
                { "Orders.ReturnRequestDays", true, "Orders", "30" },
                { "Orders.ReturnRequestNotifyEmail", true, "Orders", "" },
                { "Orders.ReturnRequestNumberMask", true, "Orders", "{ID}" },
                { "Orders.ReturnRequestsEnabled", true, "Orders", "true" }
            });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_return_requests_CreatedOn",
            table: "t_vibecommerce_orders_return_requests",
            column: "CreatedOn");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_return_requests_CustomerId",
            table: "t_vibecommerce_orders_return_requests",
            column: "CustomerId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_return_requests_OrderId",
            table: "t_vibecommerce_orders_return_requests",
            column: "OrderId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_return_requests_OrderItemId",
            table: "t_vibecommerce_orders_return_requests",
            column: "OrderItemId");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_orders_return_requests_Status",
            table: "t_vibecommerce_orders_return_requests",
            column: "Status");

        // Starting lists in the store's default language (vi-VN); identity ids, so admins can add more.
        migrationBuilder.Sql("""
            INSERT INTO t_vibecommerce_orders_return_request_reasons ("Name", "DisplayOrder") VALUES
                ('Nhận sai sản phẩm', 1), ('Đặt nhầm sản phẩm', 2), ('Sản phẩm bị lỗi hoặc hư hỏng', 3), ('Không đúng kích cỡ', 4);
            INSERT INTO t_vibecommerce_orders_return_request_actions ("Name", "DisplayOrder") VALUES
                ('Đổi sản phẩm khác', 1), ('Sửa chữa', 2), ('Hoàn tiền', 3);
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "t_vibecommerce_orders_return_request_actions");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_orders_return_request_reasons");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_orders_return_requests");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Orders.ReturnRequestDays");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Orders.ReturnRequestNotifyEmail");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Orders.ReturnRequestNumberMask");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Orders.ReturnRequestsEnabled");
    }
}

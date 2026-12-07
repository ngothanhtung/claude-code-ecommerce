using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VibeCommerce.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261207051528_ShipmentTracking : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "CarrierId",
            table: "t_vibecommerce_shipments_shipments",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true,
            defaultValue: "Manual");

        migrationBuilder.AddColumn<string>(
            name: "CarrierStatus",
            table: "t_vibecommerce_shipments_shipments",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "CodAmount",
            table: "t_vibecommerce_shipments_shipments",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "CodTransferredOn",
            table: "t_vibecommerce_shipments_shipments",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "CourierLatitude",
            table: "t_vibecommerce_shipments_shipments",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "CourierLocatedOn",
            table: "t_vibecommerce_shipments_shipments",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "CourierLongitude",
            table: "t_vibecommerce_shipments_shipments",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "CourierName",
            table: "t_vibecommerce_shipments_shipments",
            type: "character varying(450)",
            maxLength: 450,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "CourierPhone",
            table: "t_vibecommerce_shipments_shipments",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "CourierPhotoUrl",
            table: "t_vibecommerce_shipments_shipments",
            type: "character varying(2048)",
            maxLength: 2048,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "CourierVehicle",
            table: "t_vibecommerce_shipments_shipments",
            type: "character varying(450)",
            maxLength: 450,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "DeliveredOn",
            table: "t_vibecommerce_shipments_shipments",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "DestinationLatitude",
            table: "t_vibecommerce_shipments_shipments",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "DestinationLongitude",
            table: "t_vibecommerce_shipments_shipments",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ExpectedDeliveryOn",
            table: "t_vibecommerce_shipments_shipments",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "Height",
            table: "t_vibecommerce_shipments_shipments",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "LastSyncError",
            table: "t_vibecommerce_shipments_shipments",
            type: "character varying(1000)",
            maxLength: 1000,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "LastSyncedOn",
            table: "t_vibecommerce_shipments_shipments",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "Length",
            table: "t_vibecommerce_shipments_shipments",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Note",
            table: "t_vibecommerce_shipments_shipments",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "OriginLatitude",
            table: "t_vibecommerce_shipments_shipments",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "OriginLongitude",
            table: "t_vibecommerce_shipments_shipments",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "PickedUpOn",
            table: "t_vibecommerce_shipments_shipments",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "RestockedOn",
            table: "t_vibecommerce_shipments_shipments",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ServiceName",
            table: "t_vibecommerce_shipments_shipments",
            type: "character varying(450)",
            maxLength: 450,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "ShippingCost",
            table: "t_vibecommerce_shipments_shipments",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "Status",
            table: "t_vibecommerce_shipments_shipments",
            type: "integer",
            nullable: false,
            defaultValue: 10);

        migrationBuilder.AddColumn<string>(
            name: "StatusReason",
            table: "t_vibecommerce_shipments_shipments",
            type: "character varying(1000)",
            maxLength: 1000,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TrackingUrl",
            table: "t_vibecommerce_shipments_shipments",
            type: "character varying(2048)",
            maxLength: 2048,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "Weight",
            table: "t_vibecommerce_shipments_shipments",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "Width",
            table: "t_vibecommerce_shipments_shipments",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "Latitude",
            table: "t_vibecommerce_inventory_warehouses",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "Longitude",
            table: "t_vibecommerce_inventory_warehouses",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "Weight",
            table: "t_vibecommerce_catalog_products",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_shipments_shipment_events",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ShipmentId = table.Column<long>(type: "bigint", nullable: false),
                OccurredOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                CarrierStatus = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                Location = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                Latitude = table.Column<double>(type: "double precision", nullable: true),
                Longitude = table.Column<double>(type: "double precision", nullable: true),
                Source = table.Column<int>(type: "integer", nullable: false),
                CreatedById = table.Column<long>(type: "bigint", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_shipments_shipment_events", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_shipments_shipment_events_t_vibecommerce_shi~",
                    column: x => x.ShipmentId,
                    principalTable: "t_vibecommerce_shipments_shipments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "t_vibecommerce_shipments_shipment_locations",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ShipmentId = table.Column<long>(type: "bigint", nullable: false),
                RecordedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Latitude = table.Column<double>(type: "double precision", nullable: false),
                Longitude = table.Column<double>(type: "double precision", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_t_vibecommerce_shipments_shipment_locations", x => x.Id);
                table.ForeignKey(
                    name: "FK_t_vibecommerce_shipments_shipment_locations_t_vibecommerce_~",
                    column: x => x.ShipmentId,
                    principalTable: "t_vibecommerce_shipments_shipments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.InsertData(
            table: "t_vibecommerce_core_app_settings",
            columns: new[] { "Id", "IsVisibleInCommonSettingPage", "Module", "Value" },
            values: new object[,]
            {
                { "Maps.Attribution", false, "Shipments", "© OpenStreetMap contributors" },
                { "Maps.GeocoderUrl", false, "Shipments", "https://nominatim.openstreetmap.org" },
                { "Maps.TileUrl", false, "Shipments", "https://tile.openstreetmap.org/{z}/{x}/{y}.png" },
                { "Shipments.DefaultHeight", false, "Shipments", "10" },
                { "Shipments.DefaultLength", false, "Shipments", "20" },
                { "Shipments.DefaultWeight", false, "Shipments", "500" },
                { "Shipments.DefaultWidth", false, "Shipments", "15" },
                { "Shipments.DeliveredOrderStatus", false, "Shipments", "60" },
                { "Shipments.LiveSyncSeconds", false, "Shipments", "60" },
                { "Shipments.SetOrderShipping", false, "Shipments", "true" },
                { "Shipments.SyncMinutes", false, "Shipments", "30" }
            });

        migrationBuilder.UpdateData(
            table: "t_vibecommerce_inventory_warehouses",
            keyColumn: "Id",
            keyValue: 1L,
            columns: new[] { "Latitude", "Longitude" },
            values: new object[] { null, null });

        migrationBuilder.InsertData(
            table: "t_vibecommerce_shipping_shipping_providers",
            columns: new[] { "Id", "AdditionalSettings", "ConfigureUrl", "IsEnabled", "Name", "OnlyCountryIdsString", "OnlyStateOrProvinceIdsString", "ShippingPriceServiceTypeName", "ToAllShippingEnabledCountries", "ToAllShippingEnabledStatesOrProvinces" },
            values: new object[,]
            {
                { "GHN", "{\"IsSandbox\":true,\"RequiredNote\":\"CHOXEMHANGKHONGTHU\",\"PaymentTypeId\":1,\"DeclareValue\":true,\"CheckoutName\":\"Giao Hàng Nhanh (GHN)\"}", "", false, "Giao Hàng Nhanh (GHN)", null, null, "VibeCommerce.Module.ShippingGhn.Services.GhnShippingPriceProvider,VibeCommerce.Module.ShippingGhn", true, true },
                { "GrabExpress", "{\"IsSandbox\":true,\"ServiceType\":\"INSTANT\",\"VehicleType\":\"BIKE\",\"PaymentMethod\":\"CASHLESS\",\"CheckoutName\":\"Giao nhanh nội thành (Grab)\"}", "", false, "GrabExpress", null, null, "VibeCommerce.Module.ShippingGrab.Services.GrabShippingPriceProvider,VibeCommerce.Module.ShippingGrab", true, true }
            });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_shipments_shipments_CarrierId_TrackingNumber",
            table: "t_vibecommerce_shipments_shipments",
            columns: new[] { "CarrierId", "TrackingNumber" });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_shipments_shipments_Status",
            table: "t_vibecommerce_shipments_shipments",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_shipments_shipment_events_ShipmentId_Occurre~",
            table: "t_vibecommerce_shipments_shipment_events",
            columns: new[] { "ShipmentId", "OccurredOn" });

        migrationBuilder.CreateIndex(
            name: "IX_t_vibecommerce_shipments_shipment_locations_ShipmentId_Reco~",
            table: "t_vibecommerce_shipments_shipment_locations",
            columns: new[] { "ShipmentId", "RecordedOn" });

        // Shipments made before tracking: delivered when their order already is, otherwise on the way; one event each.
        migrationBuilder.Sql(
            "UPDATE \"t_vibecommerce_shipments_shipments\" s SET \"Status\" = CASE WHEN o.\"OrderStatus\" IN (60, 70, 100) THEN 50 ELSE 30 END, " +
            "\"DeliveredOn\" = CASE WHEN o.\"OrderStatus\" IN (60, 70, 100) THEN s.\"LatestUpdatedOn\" END, \"PickedUpOn\" = s.\"CreatedOn\" " +
            "FROM \"t_vibecommerce_orders_orders\" o WHERE o.\"Id\" = s.\"OrderId\";");
        migrationBuilder.Sql(
            "INSERT INTO \"t_vibecommerce_shipments_shipment_events\" (\"ShipmentId\", \"OccurredOn\", \"CreatedOn\", \"Status\", \"Description\", \"Source\", \"CreatedById\") " +
            "SELECT \"Id\", \"CreatedOn\", now(), \"Status\", 'Vận đơn tạo trước khi có theo dõi giao hàng', 4, NULL FROM \"t_vibecommerce_shipments_shipments\";");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "t_vibecommerce_shipments_shipment_events");

        migrationBuilder.DropTable(
            name: "t_vibecommerce_shipments_shipment_locations");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_shipments_shipments_CarrierId_TrackingNumber",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropIndex(
            name: "IX_t_vibecommerce_shipments_shipments_Status",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Maps.Attribution");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Maps.GeocoderUrl");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Maps.TileUrl");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Shipments.DefaultHeight");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Shipments.DefaultLength");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Shipments.DefaultWeight");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Shipments.DefaultWidth");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Shipments.DeliveredOrderStatus");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Shipments.LiveSyncSeconds");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Shipments.SetOrderShipping");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_core_app_settings",
            keyColumn: "Id",
            keyValue: "Shipments.SyncMinutes");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_shipping_shipping_providers",
            keyColumn: "Id",
            keyValue: "GHN");

        migrationBuilder.DeleteData(
            table: "t_vibecommerce_shipping_shipping_providers",
            keyColumn: "Id",
            keyValue: "GrabExpress");

        migrationBuilder.DropColumn(
            name: "CarrierId",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "CarrierStatus",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "CodAmount",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "CodTransferredOn",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "CourierLatitude",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "CourierLocatedOn",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "CourierLongitude",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "CourierName",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "CourierPhone",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "CourierPhotoUrl",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "CourierVehicle",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "DeliveredOn",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "DestinationLatitude",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "DestinationLongitude",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "ExpectedDeliveryOn",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "Height",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "LastSyncError",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "LastSyncedOn",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "Length",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "Note",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "OriginLatitude",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "OriginLongitude",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "PickedUpOn",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "RestockedOn",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "ServiceName",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "ShippingCost",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "Status",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "StatusReason",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "TrackingUrl",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "Weight",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "Width",
            table: "t_vibecommerce_shipments_shipments");

        migrationBuilder.DropColumn(
            name: "Latitude",
            table: "t_vibecommerce_inventory_warehouses");

        migrationBuilder.DropColumn(
            name: "Longitude",
            table: "t_vibecommerce_inventory_warehouses");

        migrationBuilder.DropColumn(
            name: "Weight",
            table: "t_vibecommerce_catalog_products");
    }
}

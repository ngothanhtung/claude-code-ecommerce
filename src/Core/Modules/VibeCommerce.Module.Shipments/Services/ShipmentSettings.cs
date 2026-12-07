using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Shipments.Services;

/// <summary>Shipment and map settings (app settings <c>Shipments.*</c> and <c>Maps.*</c>, edited on the back-office shipping settings page).</summary>
public sealed class ShipmentSettings
{
    public const string Prefix = "Shipments.";
    public const string MapsPrefix = "Maps.";

    public const string OpenStreetMapTiles = "https://tile.openstreetmap.org/{z}/{x}/{y}.png";
    public const string OpenStreetMapAttribution = "© OpenStreetMap contributors";
    public const string NominatimUrl = "https://nominatim.openstreetmap.org";

    /// <summary>Creating a shipment moves an order that is new / paid / invoiced to "Shipping".</summary>
    public bool SetOrderShipping { get; set; } = true;

    /// <summary>OrderStatus set when every unit of the order is delivered: 60 (Shipped) or 70 (Complete); 0 = unchanged.</summary>
    public int DeliveredOrderStatus { get; set; } = 60;

    /// <summary>Parcel defaults when the products have no weight (grams) / for the box size (cm).</summary>
    public int DefaultWeight { get; set; } = 500;

    public int DefaultLength { get; set; } = 20;

    public int DefaultWidth { get; set; } = 15;

    public int DefaultHeight { get; set; } = 10;

    /// <summary>How often open shipments of carriers with webhooks are checked again (minutes).</summary>
    public int SyncMinutes { get; set; } = 30;

    /// <summary>How often live deliveries (driver on the map) are refreshed (seconds).</summary>
    public int LiveSyncSeconds { get; set; } = 60;

    /// <summary>Map tiles (XYZ template). OpenStreetMap's own tiles are fine for a shop's traffic; use another provider for heavy use.</summary>
    public string MapTileUrl { get; set; } = OpenStreetMapTiles;

    public string MapAttribution { get; set; } = OpenStreetMapAttribution;

    /// <summary>Nominatim-compatible geocoder (empty = no address lookup; staff pin the point on the map).</summary>
    public string GeocoderUrl { get; set; } = NominatimUrl;

    public static ShipmentSettings Read(IConfiguration configuration)
    {
        var d = new ShipmentSettings();
        string Text(string key, string fallback)
        {
            var value = configuration[key];
            return value == null ? fallback : value.Trim();
        }

        return new ShipmentSettings
        {
            SetOrderShipping = configuration.GetValue(Prefix + nameof(SetOrderShipping), d.SetOrderShipping),
            DeliveredOrderStatus = configuration.GetValue(Prefix + nameof(DeliveredOrderStatus), d.DeliveredOrderStatus),
            DefaultWeight = Positive(configuration.GetValue(Prefix + nameof(DefaultWeight), d.DefaultWeight), d.DefaultWeight),
            DefaultLength = Positive(configuration.GetValue(Prefix + nameof(DefaultLength), d.DefaultLength), d.DefaultLength),
            DefaultWidth = Positive(configuration.GetValue(Prefix + nameof(DefaultWidth), d.DefaultWidth), d.DefaultWidth),
            DefaultHeight = Positive(configuration.GetValue(Prefix + nameof(DefaultHeight), d.DefaultHeight), d.DefaultHeight),
            SyncMinutes = Positive(configuration.GetValue(Prefix + nameof(SyncMinutes), d.SyncMinutes), d.SyncMinutes),
            LiveSyncSeconds = System.Math.Max(15, configuration.GetValue(Prefix + nameof(LiveSyncSeconds), d.LiveSyncSeconds)),
            MapTileUrl = Text(MapsPrefix + "TileUrl", d.MapTileUrl) is { Length: > 0 } tiles ? tiles : d.MapTileUrl,
            MapAttribution = Text(MapsPrefix + "Attribution", d.MapAttribution),
            GeocoderUrl = Text(MapsPrefix + "GeocoderUrl", d.GeocoderUrl)
        };
    }

    private static int Positive(int value, int fallback) => value > 0 ? value : fallback;

    public IReadOnlyDictionary<string, string> ToAppSettings()
    {
        static string B(bool value) => value ? "true" : "false";
        static string N(int value) => value.ToString(CultureInfo.InvariantCulture);
        return new Dictionary<string, string>
        {
            [Prefix + nameof(SetOrderShipping)] = B(SetOrderShipping),
            [Prefix + nameof(DeliveredOrderStatus)] = N(DeliveredOrderStatus),
            [Prefix + nameof(DefaultWeight)] = N(DefaultWeight),
            [Prefix + nameof(DefaultLength)] = N(DefaultLength),
            [Prefix + nameof(DefaultWidth)] = N(DefaultWidth),
            [Prefix + nameof(DefaultHeight)] = N(DefaultHeight),
            [Prefix + nameof(SyncMinutes)] = N(SyncMinutes),
            [Prefix + nameof(LiveSyncSeconds)] = N(LiveSyncSeconds),
            [MapsPrefix + "TileUrl"] = MapTileUrl ?? "",
            [MapsPrefix + "Attribution"] = MapAttribution ?? "",
            [MapsPrefix + "GeocoderUrl"] = GeocoderUrl ?? ""
        };
    }

    /// <summary>Seed rows (hidden from the common settings page).</summary>
    public static AppSetting[] SeedRows() =>
        [.. new ShipmentSettings().ToAppSettings().Select(x => new AppSetting(x.Key) { Module = "Shipments", IsVisibleInCommonSettingPage = false, Value = x.Value })];
}

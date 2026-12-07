using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Shipments.Models;

namespace VibeCommerce.Module.Shipments.Services;

public static class ShippingCarriers
{
    /// <summary>Delivered by staff, a driver booked by hand (e.g. in the Grab app) or a carrier without an integration: status set by hand.</summary>
    public const string Manual = "Manual";

    public const string Ghn = "GHN";

    public const string Grab = "GrabExpress";
}

public readonly record struct GeoPoint(double Latitude, double Longitude)
{
    public static GeoPoint? Of(double? latitude, double? longitude) =>
        latitude is { } lat && longitude is { } lng && IsValid(lat, lng) ? new GeoPoint(lat, lng) : null;

    public static bool IsValid(double latitude, double longitude) =>
        latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180 && !(latitude == 0 && longitude == 0);
}

/// <summary>Sender or receiver of a parcel.</summary>
public sealed class CarrierAddress
{
    public string Name { get; set; }

    public string Phone { get; set; }

    public string Email { get; set; }

    /// <summary>House number and street (address lines).</summary>
    public string Street { get; set; }

    /// <summary>Ward / commune (the level below the province since the 2025 reform).</summary>
    public string WardName { get; set; }

    public string ProvinceName { get; set; }

    public string CountryId { get; set; }

    public string CountryName { get; set; }

    public GeoPoint? Point { get; set; }

    public string FullAddress => string.Join(", ", new[] { Street, WardName, ProvinceName }.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()));
}

public sealed class CarrierParcel
{
    /// <summary>Grams.</summary>
    public int Weight { get; set; }

    /// <summary>Centimetres.</summary>
    public int Length { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }
}

public sealed class CarrierItem
{
    public string Name { get; set; }

    public string Code { get; set; }

    public int Quantity { get; set; }

    /// <summary>Unit price paid by the customer.</summary>
    public decimal Price { get; set; }

    /// <summary>Unit weight in grams, when known.</summary>
    public int? Weight { get; set; }
}

/// <summary>A parcel to price or book.</summary>
public sealed class CarrierRequest
{
    public long OrderId { get; set; }

    /// <summary>Our reference sent to the carrier (unique per booking attempt).</summary>
    public string ClientCode { get; set; }

    public CarrierAddress From { get; set; } = new();

    public CarrierAddress To { get; set; } = new();

    public CarrierParcel Parcel { get; set; } = new();

    public IList<CarrierItem> Items { get; set; } = [];

    /// <summary>Cash to collect from the receiver.</summary>
    public decimal CodAmount { get; set; }

    /// <summary>Value of the goods (insurance / declared value).</summary>
    public decimal GoodsValue { get; set; }

    /// <summary>Service picked from the quotes (carrier specific), null = the carrier's default.</summary>
    public string ServiceCode { get; set; }

    public string Note { get; set; }
}

public sealed class CarrierQuote
{
    public string ServiceCode { get; set; }

    public string ServiceName { get; set; }

    public decimal Fee { get; set; }

    public DateTimeOffset? ExpectedDeliveryOn { get; set; }

    /// <summary>Metres, when the carrier gives it.</summary>
    public int? Distance { get; set; }
}

public sealed class CarrierBooking
{
    public string TrackingNumber { get; set; }

    public string ServiceName { get; set; }

    public decimal? Fee { get; set; }

    public DateTimeOffset? ExpectedDeliveryOn { get; set; }

    public string TrackingUrl { get; set; }

    public string CarrierStatus { get; set; }

    public ShipmentStatus Status { get; set; } = ShipmentStatus.Pending;
}

public sealed class CourierInfo
{
    public string Name { get; set; }

    public string Phone { get; set; }

    public string Vehicle { get; set; }

    public string PhotoUrl { get; set; }

    public GeoPoint? Location { get; set; }
}

/// <summary>A past step the carrier reports with the current state (e.g. GHN's order log).</summary>
public sealed record CarrierHistoryEntry(string CarrierStatus, ShipmentStatus Status, DateTimeOffset OccurredOn, string Description, string Location);

/// <summary>What a carrier tells about a parcel (tracking call or webhook). Null fields are unknown / unchanged.</summary>
public sealed class CarrierUpdate
{
    public string TrackingNumber { get; set; }

    public string CarrierStatus { get; set; }

    /// <summary>Null when the carrier status means nothing for the journey (e.g. a fee update).</summary>
    public ShipmentStatus? Status { get; set; }

    public DateTimeOffset? OccurredOn { get; set; }

    public string Description { get; set; }

    public string Reason { get; set; }

    public string Location { get; set; }

    public string TrackingUrl { get; set; }

    public decimal? Fee { get; set; }

    public decimal? CodAmount { get; set; }

    public DateTimeOffset? CodTransferredOn { get; set; }

    public DateTimeOffset? ExpectedDeliveryOn { get; set; }

    public CourierInfo Courier { get; set; }

    public IList<CarrierHistoryEntry> History { get; set; } = [];
}

/// <summary>A webhook call as received (the carrier checks its own secret).</summary>
public sealed class CarrierWebhook
{
    public string Body { get; init; }

    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, string> Query { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public string Header(string name) => Headers.TryGetValue(name, out var value) ? value : null;

    public string QueryValue(string name) => Query.TryGetValue(name, out var value) ? value : null;
}

[Flags]
public enum CarrierFeatures
{
    None = 0,
    Quote = 1,
    Booking = 2,
    Cancel = 4,
    Label = 8,
    /// <summary>Gives the driver's position while delivering.</summary>
    LiveLocation = 16,
    /// <summary>Needs exact pickup / drop-off coordinates.</summary>
    NeedsCoordinates = 32,
    Webhook = 64
}

/// <summary>
/// A delivery company the back office can book (one per carrier module, registered as <c>IShippingCarrier</c>).
/// Its settings live in its <c>ShippingProvider</c> row; <see cref="IsAvailable"/> = enabled and configured.
/// Errors are messages for staff (Vietnamese).
/// </summary>
public interface IShippingCarrier
{
    string Id { get; }

    string Name { get; }

    CarrierFeatures Features { get; }

    Task<bool> IsAvailable();

    Task<Result<IList<CarrierQuote>>> Quote(CarrierRequest request);

    Task<Result<CarrierBooking>> Book(CarrierRequest request);

    Task<Result> Cancel(Shipment shipment, string reason);

    Task<Result<CarrierUpdate>> Track(Shipment shipment);

    /// <summary>A printable label page (opened by staff right away: such links expire).</summary>
    Task<Result<string>> GetLabelUrl(Shipment shipment);

    /// <summary>Checks the webhook's secret and reads it; <see cref="ResultErrors.Forbidden"/> when the secret is wrong.</summary>
    Task<Result<CarrierUpdate>> ParseWebhook(CarrierWebhook webhook);
}

public static class CarrierPhone
{
    /// <summary>Vietnamese numbers in E.164 without "+" (0901234567 → 84901234567), as Grab wants them.</summary>
    public static string ToE164(string phone, string countryCode = "84")
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return phone;
        }

        var digits = new string([.. phone.Where(char.IsDigit)]);
        if (phone.TrimStart().StartsWith('+'))
        {
            return digits;
        }

        if (digits.StartsWith("00", StringComparison.Ordinal))
        {
            return digits[2..];
        }

        return digits.StartsWith('0') ? countryCode + digits[1..] : digits;
    }

    /// <summary>Local format (84901234567 / +84 90… → 0901234567), as GHN wants it.</summary>
    public static string ToLocal(string phone, string countryCode = "84")
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return phone;
        }

        var digits = new string([.. phone.Where(char.IsDigit)]);
        return digits.StartsWith(countryCode, StringComparison.Ordinal) && digits.Length > 10 ? "0" + digits[countryCode.Length..] : digits;
    }
}

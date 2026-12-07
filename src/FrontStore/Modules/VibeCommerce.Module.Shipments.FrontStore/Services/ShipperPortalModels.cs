using System;
using System.Collections.Generic;
using VibeCommerce.Module.Shipments.Models;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Shipments.FrontStore.Services;

/// <summary>Steps a shipper may report (the API takes these names; the portal shows them as buttons).</summary>
public static class ShipperActions
{
    /// <summary>Picked up at the warehouse → in transit.</summary>
    public const string PickedUp = "picked-up";

    /// <summary>On the way to the receiver → out for delivery.</summary>
    public const string OutForDelivery = "out-for-delivery";

    /// <summary>Handed over (cash on delivery collected) → delivered.</summary>
    public const string Delivered = "delivered";

    /// <summary>Could not deliver (reason required) → delivery failed; the shipper tries again or brings it back.</summary>
    public const string Failed = "failed";

    /// <summary>Bringing it back to the shop (reason required) → returning. Staff mark it returned when it arrives (stock comes back then).</summary>
    public const string Returning = "returning";

    public static readonly string[] All = [PickedUp, OutForDelivery, Delivered, Failed, Returning];

    /// <summary>What the shipper may report from <paramref name="status"/> (cancelled / returned / problem are for staff only).</summary>
    public static IReadOnlyList<string> From(ShipmentStatus status) => status switch
    {
        ShipmentStatus.Pending or ShipmentStatus.PickingUp => [PickedUp, OutForDelivery],
        ShipmentStatus.InTransit => [OutForDelivery, Delivered, Failed],
        ShipmentStatus.OutForDelivery => [Delivered, Failed],
        ShipmentStatus.DeliveryFailed => [OutForDelivery, Returning],
        _ => []
    };

    public static ShipmentStatus? Target(string action) => action switch
    {
        PickedUp => ShipmentStatus.InTransit,
        OutForDelivery => ShipmentStatus.OutForDelivery,
        Delivered => ShipmentStatus.Delivered,
        Failed => ShipmentStatus.DeliveryFailed,
        Returning => ShipmentStatus.Returning,
        _ => null
    };

    public static bool NeedsReason(string action) => action is Failed or Returning;
}

/// <summary>Error codes of <see cref="IShipperPortalService"/> (Store API <c>code</c>; the portal shows <see cref="Message"/> translated).</summary>
public static class ShipperPortalErrors
{
    /// <summary>The signed-in account is not an active shipper.</summary>
    public const string NotShipper = "shipper-only";

    public const string ActionNotAllowed = "shipment-action-not-allowed";

    public const string ReasonRequired = "shipment-reason-required";

    /// <summary>Delivering a cash-on-delivery parcel needs the shipper to confirm the cash was collected.</summary>
    public const string CodNotConfirmed = "shipment-cod-not-confirmed";

    public const string InvalidLocation = "location-invalid";

    /// <summary>English UI-string key of the message.</summary>
    public static string Message(string code) => code switch
    {
        NotShipper => "This page is for the shop's delivery people.",
        ActionNotAllowed => "This step cannot be reported for the shipment now.",
        ReasonRequired => "Please enter the reason.",
        CodNotConfirmed => "Confirm that you collected the cash on delivery.",
        InvalidLocation => "Your position could not be read.",
        _ => "The shipment was not found."
    };
}

/// <summary>Home of the shipper portal: the shipper and their workload.</summary>
public sealed record ShipperSummary(
    long Id,
    string FullName,
    string Email,
    string PhoneNumber,
    int ToPickUp,
    int OnTheWay,
    int DeliveredToday,
    decimal CodToHandOver,
    int CodShipmentsToHandOver);

/// <summary>A shipment in the shipper's lists.</summary>
public sealed record ShipperShipmentItem(
    long Id,
    long OrderId,
    int Status,
    string StatusKey,
    string RecipientName,
    string RecipientPhone,
    string Address,
    decimal CodAmount,
    int Quantity,
    DateTimeOffset CreatedOn,
    DateTimeOffset? DeliveredOn,
    bool IsMoving);

public sealed record ShipperShipmentLine(string ProductName, string ProductSku, int Quantity);

/// <summary>Everything the shipper needs to deliver a parcel (no prices besides the cash to collect).</summary>
public sealed class ShipperShipmentDetail
{
    public long Id { get; init; }

    public long OrderId { get; init; }

    public int Status { get; init; }

    public string StatusKey { get; init; }

    public string StatusReason { get; init; }

    public string TrackingNumber { get; init; }

    public DateTimeOffset CreatedOn { get; init; }

    public DateTimeOffset? PickedUpOn { get; init; }

    public DateTimeOffset? DeliveredOn { get; init; }

    public decimal CodAmount { get; init; }

    /// <summary>The shop received the collected cash.</summary>
    public DateTimeOffset? CodTransferredOn { get; init; }

    public string RecipientName { get; init; }

    public string RecipientPhone { get; init; }

    public string Address { get; init; }

    public string WarehouseName { get; init; }

    public string WarehouseAddress { get; init; }

    public string WarehousePhone { get; init; }

    /// <summary>The shop's note on the shipment.</summary>
    public string Note { get; init; }

    /// <summary>The customer's note on the order.</summary>
    public string OrderNote { get; init; }

    public MapPoint Origin { get; init; }

    public MapPoint Destination { get; init; }

    /// <summary>The shipper's position last shared for this shipment.</summary>
    public MapPoint Courier { get; init; }

    /// <summary>The position is recorded while the shipper shares it.</summary>
    public bool IsMoving { get; init; }

    /// <summary>Steps the shipper may report now (<see cref="ShipperActions"/>).</summary>
    public IReadOnlyList<string> Actions { get; init; } = [];

    public IList<ShipperShipmentLine> Items { get; init; } = [];

    /// <summary>Newest first.</summary>
    public IList<ShipmentEventVm> Events { get; init; } = [];
}

/// <summary>A step reported by the shipper.</summary>
public sealed class ShipperStatusInput
{
    /// <summary>One of <see cref="ShipperActions"/>.</summary>
    public string Action { get; set; }

    /// <summary>Required for "failed" and "returning"; optional note otherwise.</summary>
    public string Note { get; set; }

    /// <summary>Delivered: the shipper collected the cash on delivery (required when there is some).</summary>
    public bool CodCollected { get; set; }

    /// <summary>Where the shipper was (optional, recorded with the step).</summary>
    public double? Latitude { get; set; }

    public double? Longitude { get; set; }
}

public static class ShipperTabs
{
    /// <summary>Waiting to be picked up.</summary>
    public const string ToPickUp = "pickup";

    /// <summary>Picked up and not finished (in transit, delivering, failed attempt, on the way back).</summary>
    public const string OnTheWay = "delivering";

    /// <summary>Finished in the last 30 days.</summary>
    public const string Done = "done";

    public static readonly string[] All = [ToPickUp, OnTheWay, Done];
}

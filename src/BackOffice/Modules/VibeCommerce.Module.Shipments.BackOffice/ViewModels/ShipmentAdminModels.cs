using System;
using System.Collections.Generic;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Shipments.Models;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Shipments.BackOffice.ViewModels;

public record ShipmentListItem(
    long Id,
    string TrackingNumber,
    long OrderId,
    string WarehouseName,
    DateTimeOffset CreatedOn,
    string CarrierId,
    string ServiceName,
    ShipmentStatus Status,
    string CarrierStatus,
    string StatusReason,
    decimal? ShippingCost,
    decimal CodAmount,
    string ReceiverName,
    DateTimeOffset? DeliveredOn,
    string LastSyncError,
    long? ShipperId,
    string ShipperName,
    DateTimeOffset? CodTransferredOn);

public record ShipmentDetail
{
    public long Id { get; init; }
    public long OrderId { get; init; }
    public long? VendorId { get; init; }
    public string WarehouseName { get; init; }
    public string TrackingNumber { get; init; }
    public DateTimeOffset CreatedOn { get; init; }
    public ShipmentAddress ShippingAddress { get; init; }
    public IEnumerable<ShipmentDetailItem> Items { get; init; }

    public string CarrierId { get; init; }
    public decimal? ShippingCost { get; init; }
    public decimal CodAmount { get; init; }
    public DateTimeOffset? CodTransferredOn { get; init; }
    public int? Weight { get; init; }
    public int? Length { get; init; }
    public int? Width { get; init; }
    public int? Height { get; init; }
    public string Note { get; init; }
    public DateTimeOffset? LastSyncedOn { get; init; }
    public string LastSyncError { get; init; }
    public DateTimeOffset? RestockedOn { get; init; }

    /// <summary>Manual shipments: the store's shipper delivering it (shipper portal).</summary>
    public long? ShipperId { get; init; }
    public string ShipperName { get; init; }
    public string ShipperPhone { get; init; }

    /// <summary>A shipper can be (re)assigned: manual shipment still on its way.</summary>
    public bool CanAssignShipper { get; set; }

    /// <summary>Status, journey, courier and map points.</summary>
    public ShipmentTrackingVm Tracking { get; set; }

    public CarrierOption Carrier { get; set; }

    public bool CanCancel { get; set; }

    public bool CanSetStatus { get; set; }
}

public record ShipmentAddress
{
    public string AddressLine1 { get; init; }
    public string AddressLine2 { get; init; }
    public string ContactName { get; init; }
    public string DistrictName { get; init; }
    public string StateOrProvinceName { get; init; }
    public string Phone { get; init; }
}

public record ShipmentDetailItem
{
    public long Id { get; init; }
    public long ProductId { get; init; }
    public string ProductName { get; init; }
    public string ProductSku { get; init; }
    public int Quantity { get; init; }
}

/// <summary>Filter values of the shipment grid (search.predicateObject).</summary>
public sealed class ShipmentGridSearch
{
    public string TrackingNumber { get; set; }

    public long? OrderId { get; set; }

    public GridDateRange CreatedOn { get; set; }

    /// <summary>Date filter of the list (<c>30d</c> or <c>yyyy-MM-dd..yyyy-MM-dd</c>).</summary>
    public string Created { get; set; }

    public IList<ShipmentStatus> Status { get; set; }

    public IList<string> Carrier { get; set; }

    /// <summary>Shipments of these shippers (ids).</summary>
    public IList<long> Shipper { get; set; }

    /// <summary>Contains "held": delivered with cash on delivery not yet handed over to the store.</summary>
    public IList<string> Cod { get; set; }
}

/// <summary>A row of the shipper list (shipper portal accounts) with their delivery figures.</summary>
public record ShipperListItem(long Id, string Email, string FullName, string PhoneNumber, bool IsActive, DateTimeOffset CreatedOn, DateTimeOffset? LastSignedInOn,
    bool IsPendingInvite, int OpenShipments, int Delivered30Days, int CodHeldCount, decimal CodHeldAmount);

/// <summary>A shipper in the pickers of the shipment dialogs.</summary>
public record ShipperOption(long Id, string Name, string PhoneNumber, int OpenShipments);

/// <summary>GHN connection as edited by staff: the token is never sent back (<see cref="HasToken"/>; empty = keep).</summary>
public sealed class GhnSettingsForm
{
    public string Token { get; set; }

    public bool HasToken { get; set; }

    public long ShopId { get; set; }

    public bool IsSandbox { get; set; } = true;

    public string ApiBaseUrl { get; set; }

    public string RequiredNote { get; set; }

    public int PaymentTypeId { get; set; } = 1;

    public bool DeclareValue { get; set; } = true;

    public bool OfferAtCheckout { get; set; }

    public string CheckoutName { get; set; }

    public bool IsEnabled { get; set; }

    /// <summary>Read only: the address to register at GHN (contains the webhook secret).</summary>
    public string WebhookUrl { get; set; }
}

public sealed class GrabSettingsForm
{
    public string ClientId { get; set; }

    public string ClientSecret { get; set; }

    public bool HasClientSecret { get; set; }

    public bool IsSandbox { get; set; } = true;

    public string ApiBaseUrl { get; set; }

    public string TokenUrl { get; set; }

    public string ServiceType { get; set; }

    public string VehicleType { get; set; }

    public string PaymentMethod { get; set; }

    public string SenderName { get; set; }

    public string SenderPhone { get; set; }

    public string SenderEmail { get; set; }

    public bool OfferAtCheckout { get; set; }

    public string CheckoutName { get; set; }

    /// <summary>Value Grab sends in the Authorization header of its webhook (shown so staff can register it).</summary>
    public string WebhookSecret { get; set; }

    public bool IsEnabled { get; set; }

    /// <summary>Read only: the address to register at Grab.</summary>
    public string WebhookUrl { get; set; }
}

public sealed record GhnShop(long Id, string Name, string Phone, string Address);

public sealed record CarrierTestResult(string Message, IList<GhnShop> Shops);

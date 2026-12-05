namespace VibeCommerce.Module.Orders.Models;

/// <summary>Lifecycle of a return request (nopCommerce-style).</summary>
public enum ReturnRequestStatus
{
    Pending = 10,

    Received = 20,

    ReturnAuthorized = 30,

    ItemsRepaired = 40,

    ItemsRefunded = 50,

    RequestRejected = 60,

    Cancelled = 70
}

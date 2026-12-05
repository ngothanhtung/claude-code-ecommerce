using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Services;

/// <summary>Return request settings (common settings page, group "Orders").</summary>
public record ReturnRequestSettings(bool Enabled, int Days, string NumberMask, string NotifyEmail)
{
    /// <summary>Order statuses whose items may be returned: the goods reached the shopper.</summary>
    public static readonly OrderStatus[] ReturnableStatuses = [OrderStatus.Shipped, OrderStatus.Complete];
}

/// <summary>A translated choice of the reason / action lists.</summary>
public record ReturnRequestOption(long Id, string Name);

/// <summary>An order line and how many of its units can still be returned.</summary>
public record ReturnableItem(OrderItem Item, int RequestedQuantity)
{
    public int AvailableQuantity => Math.Max(Item.Quantity - RequestedQuantity, 0);
}

/// <summary>What the return form needs: the order (items with products loaded), the lines and both lists.</summary>
public record ReturnableOrder(Order Order, IList<ReturnableItem> Items, IList<ReturnRequestOption> Reasons, IList<ReturnRequestOption> Actions);

public class ReturnRequestLine
{
    public long OrderItemId { get; set; }

    public int Quantity { get; set; }
}

/// <summary>One submission of the return form: one request is created per line with a quantity.</summary>
public class ReturnRequestSubmission
{
    public long OrderId { get; set; }

    public List<ReturnRequestLine> Items { get; set; } = [];

    public long? ReasonId { get; set; }

    public long? ActionId { get; set; }

    public string Comments { get; set; }
}

/// <summary>Error codes of <see cref="IReturnRequestService"/> (besides <see cref="ResultErrors.NotFound"/>); <see cref="IReturnRequestService.Describe"/> gives the shopper's message.</summary>
public static class ReturnRequestErrors
{
    public const string Disabled = "returns-disabled";

    public const string NotAllowed = "return-not-allowed";

    public const string NoItems = "return-no-items";

    public const string InvalidQuantity = "return-invalid-quantity";

    public const string InvalidReason = "return-invalid-reason";

    public const string InvalidAction = "return-invalid-action";
}

/// <summary>
/// Return requests (nopCommerce "Return requests"): which orders and lines a shopper may return, the form's
/// lists, submissions, numbering and the emails. Used by both storefronts and the back office.
/// </summary>
public interface IReturnRequestService
{
    ReturnRequestSettings GetSettings();

    /// <summary>The order of <paramref name="customerId"/> with its returnable lines, or an error code (not found, disabled, not allowed).</summary>
    Task<Result<ReturnableOrder>> GetReturnableOrder(long orderId, long customerId);

    /// <summary>Whether the order page shows "Return items": returns enabled, order eligible, some unit left to return.</summary>
    Task<bool> CanRequestReturn(long orderId, long customerId);

    /// <summary>Creates the requests (status Pending), numbers them and sends the emails.</summary>
    Task<Result<IList<ReturnRequest>>> Submit(long customerId, ReturnRequestSubmission submission);

    /// <summary>The shopper's requests, newest first (order item and product loaded).</summary>
    Task<IList<ReturnRequest>> GetCustomerRequests(long customerId);

    Task<IList<ReturnRequestOption>> GetReasons();

    Task<IList<ReturnRequestOption>> GetActions();

    /// <summary>The shopper's message for an error code of this service.</summary>
    string Describe(string error);

    /// <summary>Emails the customer the request's current status (status changed in the back office).</summary>
    Task NotifyStatusChanged(ReturnRequest request);
}

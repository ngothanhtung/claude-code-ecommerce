using System;
using System.Collections.Generic;
using VibeCommerce.Module.Orders.Services;

namespace VibeCommerce.Module.Orders.FrontStoreWeb.ViewModels;

/// <summary>The return form of an order (user/orders/{id}/return).</summary>
public class ReturnRequestFormVm
{
    public long OrderId { get; set; }

    public DateTimeOffset OrderedOn { get; set; }

    public IList<ReturnRequestFormItemVm> Items { get; set; } = [];

    public IList<ReturnRequestOption> Reasons { get; set; } = [];

    public IList<ReturnRequestOption> Actions { get; set; } = [];

    /// <summary>What the shopper posted (kept when the form comes back with an error).</summary>
    public ReturnRequestSubmission Submission { get; set; } = new();

    public string Error { get; set; }
}

public class ReturnRequestFormItemVm
{
    public long OrderItemId { get; set; }

    public string ProductName { get; set; }

    public string ImageUrl { get; set; }

    public string Options { get; set; }

    public string PriceText { get; set; }

    public int OrderedQuantity { get; set; }

    public int AvailableQuantity { get; set; }
}

/// <summary>A row of the shopper's "Return requests" page (user/returns).</summary>
public class ReturnRequestListItemVm
{
    public string CustomNumber { get; set; }

    public long OrderId { get; set; }

    public string ProductName { get; set; }

    public string ImageUrl { get; set; }

    public string Options { get; set; }

    public int Quantity { get; set; }

    public string ReasonForReturn { get; set; }

    public string RequestedAction { get; set; }

    public string CustomerComments { get; set; }

    /// <summary>UI-string key of the status (English).</summary>
    public string StatusKey { get; set; }

    public bool IsClosed { get; set; }

    public DateTimeOffset CreatedOn { get; set; }
}

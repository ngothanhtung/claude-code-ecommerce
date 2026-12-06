using System;
using System.Collections.Generic;

namespace VibeCommerce.Module.Orders.BackOffice.ViewModels;

/// <summary>Search object of POST api/affiliates/grid.</summary>
public class AffiliateGridFilter
{
    /// <summary>Name, email, phone, company or friendly name, or the id.</summary>
    public string Search { get; set; }

    /// <summary>active | inactive.</summary>
    public List<string> Statuses { get; set; } = [];

    /// <summary>Store-local day range, see <c>GridFilter.WhereInDateRange</c>.</summary>
    public string Created { get; set; }
}

public record AffiliateGridItem
{
    public long Id { get; init; }

    public string Name { get; init; }

    public string Email { get; init; }

    public string Phone { get; init; }

    public string Company { get; init; }

    public string FriendlyUrlName { get; init; }

    public bool IsActive { get; init; }

    /// <summary>Registered customers.</summary>
    public int CustomerCount { get; init; }

    public int OrderCount { get; init; }

    public DateTimeOffset CreatedOn { get; init; }
}

/// <summary>What the affiliate brought: referred customers and their top-level orders (lost orders = canceled, refunded, payment failed).</summary>
public record AffiliateStats
{
    /// <summary>Registered customers (guests never order: checkout needs an account).</summary>
    public int CustomerCount { get; init; }

    /// <summary>Visitors who followed the link and have not registered (yet).</summary>
    public int GuestCount { get; init; }

    public int OrderCount { get; init; }

    /// <summary>Order totals of the orders that are not lost.</summary>
    public decimal OrderTotal { get; init; }

    public int LostOrderCount { get; init; }
}

public class AffiliateForm
{
    public bool IsActive { get; set; } = true;

    /// <summary>Contact name (required).</summary>
    public string ContactName { get; set; }

    public string Email { get; set; }

    public string Phone { get; set; }

    public string Company { get; set; }

    public string AddressLine1 { get; set; }

    public string AddressLine2 { get; set; }

    public string CountryId { get; set; }

    public long? StateOrProvinceId { get; set; }

    public long? DistrictId { get; set; }

    public string City { get; set; }

    public string ZipCode { get; set; }

    /// <summary>Normalized to a lower-case URL-safe name on save; empty = only the id link.</summary>
    public string FriendlyUrlName { get; set; }

    public string AdminComment { get; set; }
}

public class AffiliateDetail : AffiliateForm
{
    public long Id { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }

    /// <summary>Storefront link with the id (<c>{FrontStore:BaseUrl}/?affiliateid=12</c>).</summary>
    public string Url { get; set; }

    /// <summary>Storefront link with the friendly name, when there is one.</summary>
    public string FriendlyUrl { get; set; }

    public AffiliateStats Stats { get; set; }
}

public record AffiliateOption(long Id, string Name, bool IsActive);

public class AffiliateOrderGridFilter
{
    /// <summary>OrderStatus values.</summary>
    public List<int> Statuses { get; set; } = [];

    public string Created { get; set; }
}

/// <summary>A registered customer the affiliate referred.</summary>
public record AffiliateCustomerItem
{
    public long Id { get; init; }

    public string FullName { get; init; }

    public string Email { get; init; }

    public int OrderCount { get; init; }

    public DateTimeOffset CreatedOn { get; init; }
}

public record AffiliateOrderItem
{
    public long Id { get; init; }

    public DateTimeOffset CreatedOn { get; init; }

    public long CustomerId { get; init; }

    public string CustomerName { get; init; }

    public string OrderStatus { get; init; }

    public decimal OrderTotal { get; init; }
}

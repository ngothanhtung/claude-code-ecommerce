using System;
using VibeCommerce.Infrastructure.Web.SmartTable;

namespace VibeCommerce.Module.Vendors.BackOffice.ViewModels;

public record VendorGridItem(long Id, string Name, string Email, bool IsActive, string Slug, DateTimeOffset CreatedOn);

public record VendorOption(long Id, string Name, string Slug);

/// <summary>Filter values of the vendor grid (search.predicateObject).</summary>
public sealed class VendorGridSearch
{
    public string Email { get; set; }

    public GridDateRange CreatedOn { get; set; }
}

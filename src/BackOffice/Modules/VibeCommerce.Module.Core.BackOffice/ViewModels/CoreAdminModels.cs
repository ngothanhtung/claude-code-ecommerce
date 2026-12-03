using System;
using System.Collections.Generic;
using VibeCommerce.Infrastructure.Web.SmartTable;

namespace VibeCommerce.Module.Core.BackOffice.ViewModels;

/// <summary>An id/name pair for pickers.</summary>
public record Option<TId>(TId Id, string Name);

public record CountryListItem(string Id, string Name, string Code3, bool IsShippingEnabled, bool IsBillingEnabled, bool IsCityEnabled, bool IsZipCodeEnabled, bool IsDistrictEnabled);

public record StateOrProvinceListItem(long Id, string Name, string Code, string CountryId);

public record CustomerGroupListItem(long Id, string Name, string Description, bool IsActive, DateTimeOffset CreatedOn);

public record WidgetTypeItem(string Id, string Name, string CreateUrl);

public record WidgetInstanceListItem(long Id, string Name, string WidgetType, string WidgetZone, DateTimeOffset CreatedOn, string EditUrl,
    DateTimeOffset? PublishStart, DateTimeOffset? PublishEnd, int DisplayOrder);

public record WidgetZoneItem(long Id, string Name, string Description);

public record EntityLookupItem(long Id, string Name, string Slug, string EntityTypeId, string EntityTypeName);

public record UserQuickSearchItem(long Id, string FullName, string Email, string PhoneNumber);

public record UserListItem(long Id, string Email, string FullName, DateTimeOffset CreatedOn, IEnumerable<string> Roles, IEnumerable<string> CustomerGroups);

/// <summary>Filter values of the name-searchable grids (countries, states/provinces).</summary>
public sealed class NameGridSearch
{
    public string Name { get; set; }
}

/// <summary>Filter values of the customer group grid.</summary>
public sealed class CustomerGroupGridSearch
{
    public string Name { get; set; }

    public GridDateRange CreatedOn { get; set; }
}

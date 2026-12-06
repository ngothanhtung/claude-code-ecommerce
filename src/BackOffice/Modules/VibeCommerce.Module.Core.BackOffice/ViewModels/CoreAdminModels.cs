using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Web.SmartTable;

namespace VibeCommerce.Module.Core.BackOffice.ViewModels;

/// <summary>An id/name pair for pickers.</summary>
public record Option<TId>(TId Id, string Name);

public record CountryListItem(string Id, string Name, string Code3, bool IsShippingEnabled, bool IsBillingEnabled, bool IsCityEnabled, bool IsZipCodeEnabled, bool IsDistrictEnabled);

public record StateOrProvinceListItem(long Id, string Name, string Code, string CountryId);

public record CustomerGroupListItem(long Id, string Name, string Description, bool IsActive, DateTimeOffset CreatedOn);

public record WidgetTypeItem(string Id, string Name, string CreateUrl);

/// <summary>A widget instance in the list, with every zone it is placed in.</summary>
public record WidgetInstanceListItem(long Id, string Name, string WidgetType, long? WidgetCategoryId, string WidgetCategory, IList<WidgetPlacementItem> Placements,
    DateTimeOffset CreatedOn, string EditUrl, DateTimeOffset? PublishStart, DateTimeOffset? PublishEnd);

/// <summary>A widget group of the back office, with how many widgets it holds.</summary>
public record WidgetCategoryItem(long Id, string Name, string Description, int DisplayOrder, int WidgetCount);

public class WidgetCategoryForm
{
    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(450)]
    public string Name { get; set; }

    public string Description { get; set; }

    public int DisplayOrder { get; set; }
}

/// <summary><c>WidgetZone</c> = the zone's custom name, else its default name.</summary>
public record WidgetPlacementItem(long WidgetZoneId, string WidgetZone, int DisplayOrder);

/// <summary>
/// A widget zone for the back office. <see cref="Name"/> / <see cref="Description"/> are the defaults (the admin
/// app labels standard zones by <see cref="Key"/> in its own language), <see cref="CustomName"/> /
/// <see cref="CustomDescription"/> what an admin typed; <see cref="Themes"/> = installed themes whose views render it,
/// <see cref="ShownByCurrentTheme"/> = the store's theme renders it (the Next.js storefront renders the standard zones),
/// null when unknown: no storefront has published its themes' zones yet (it does at startup).
/// </summary>
public record WidgetZoneItem(long Id, string Key, string Name, string Description, string CustomName, string CustomDescription,
    string Page, bool IsStandard, int WidgetCount, IList<string> Themes, bool? ShownByCurrentTheme);

/// <summary>What admins may change on a widget zone: a name and description of their own (empty = the default).</summary>
public class WidgetZoneForm
{
    [StringLength(450)]
    public string CustomName { get; set; }

    public string CustomDescription { get; set; }
}

public record EntityLookupItem(long Id, string Name, string Slug, string EntityTypeId, string EntityTypeName);

public record UserQuickSearchItem(long Id, string FullName, string Email, string PhoneNumber);

public record CustomerListItem(long Id, string Email, string FullName, DateTimeOffset CreatedOn, IEnumerable<string> Roles, IEnumerable<string> CustomerGroups);

/// <summary>A row of the staff list. <c>CanEdit</c> false = holds permissions the signed-in user lacks (read only for them);
/// <c>IsPendingInvite</c> = invited, has not set a password yet.</summary>
public record StaffListItem(long Id, string Email, string FullName, DateTimeOffset CreatedOn, IEnumerable<string> Roles, bool IsActive, bool IsCurrentUser,
    DateTimeOffset? LastSignedInOn, bool TwoFactorEnabled, bool IsPendingInvite, bool CanEdit);

/// <summary>Answer of POST api/staff: the new account, and a warning when the invitation email could not be sent.</summary>
public record StaffCreated(long Id, string Warning);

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

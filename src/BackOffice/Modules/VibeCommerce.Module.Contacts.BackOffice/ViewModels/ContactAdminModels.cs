using System;
using VibeCommerce.Infrastructure.Web.SmartTable;

namespace VibeCommerce.Module.Contacts.BackOffice.ViewModels;

public record ContactListItem(long Id, string FullName, string ContactArea, DateTimeOffset CreatedOn, string Content);

public record ContactAreaListItem(long Id, string Name, bool IsDeleted);

/// <summary>Filter values of the contact grid (search.predicateObject).</summary>
public sealed class ContactGridSearch
{
    public string FullName { get; set; }

    public long? ContactAreaId { get; set; }

    public GridDateRange CreatedOn { get; set; }
}

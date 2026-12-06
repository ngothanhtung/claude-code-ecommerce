using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Models;

/// <summary>
/// An affiliate partner (nopCommerce-style): a third party sending shoppers with a link <c>?affiliateid={Id}</c> or
/// <c>?affiliate={FriendlyUrlName}</c>. The shopper's account remembers the affiliate (<see cref="User.AffiliateId"/>) and
/// every order they place is tagged with it while the affiliate is active. Deleting only hides it (orders keep it).
/// </summary>
public class Affiliate : EntityBase
{
    public Affiliate()
    {
        CreatedOn = DateTimeOffset.UtcNow;
        LatestUpdatedOn = CreatedOn;
    }

    /// <summary>Contact name (<see cref="Address.ContactName"/>), phone and postal address.</summary>
    public long AddressId { get; set; }

    public Address Address { get; set; }

    [StringLength(450)]
    public string Email { get; set; }

    [StringLength(450)]
    public string Company { get; set; }

    /// <summary>Lower-case URL-safe name for <c>?affiliate=</c>, unique; null = only the id link.</summary>
    [StringLength(450)]
    public string FriendlyUrlName { get; set; }

    /// <summary>Internal note, never shown to shoppers.</summary>
    public string AdminComment { get; set; }

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }
}

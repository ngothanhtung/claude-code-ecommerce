using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Models;

/// <summary>
/// An affiliate partner sending shoppers with a link <c>?affiliateid={Id}</c> or <c>?affiliate={FriendlyUrlName}</c>.
/// Created by the store or applied for by a customer account (<see cref="UserId"/>). The shopper's account remembers the
/// affiliate (<see cref="User.AffiliateId"/>, <see cref="User.AffiliateAssignedOn"/>) and orders placed inside the
/// attribution window earn the affiliate a commission while it is active. Deleting only hides it (orders keep it).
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

    /// <summary>The customer account behind the affiliate (one per account); null = a partner without an account.</summary>
    public long? UserId { get; set; }

    public User User { get; set; }

    [StringLength(450)]
    public string Email { get; set; }

    [StringLength(450)]
    public string Company { get; set; }

    /// <summary>Lower-case URL-safe name for <c>?affiliate=</c>, unique; null = only the id link.</summary>
    [StringLength(450)]
    public string FriendlyUrlName { get; set; }

    /// <summary>Internal note, never shown to shoppers.</summary>
    public string AdminComment { get; set; }

    public AffiliateStatus Status { get; set; } = AffiliateStatus.Active;

    /// <summary>Why the application was refused or the affiliate suspended; shown to the affiliate.</summary>
    [StringLength(1000)]
    public string StatusReason { get; set; }

    /// <summary>Commission percent of this affiliate; null = its tier's rate, else setting Affiliates.DefaultCommissionRate.
    /// Category / brand / product rules still win for their products.</summary>
    public decimal? CommissionRate { get; set; }

    /// <summary>Current tier (set automatically from the approved sales unless <see cref="IsTierLocked"/>); null = none.</summary>
    public long? TierId { get; set; }

    public AffiliateTier Tier { get; set; }

    /// <summary>The store chose the tier: sales no longer move the affiliate up or down.</summary>
    public bool IsTierLocked { get; set; }

    /// <summary>Where and how the affiliate promotes the store (pages, channels), as they described it.</summary>
    [StringLength(2000)]
    public string Channels { get; set; }

    [StringLength(450)]
    public string PayoutBankName { get; set; }

    [StringLength(450)]
    public string PayoutAccountNumber { get; set; }

    [StringLength(450)]
    public string PayoutAccountHolder { get; set; }

    /// <summary>When the applicant accepted the program terms.</summary>
    public DateTimeOffset? TermsAcceptedOn { get; set; }

    public DateTimeOffset? ApprovedOn { get; set; }

    public bool IsDeleted { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }

    /// <summary>Gets customers and earns commissions.</summary>
    public bool IsActive => Status == AffiliateStatus.Active && !IsDeleted;
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Orders.Models;

public enum AffiliatePayoutStatus
{
    Requested = 10,

    Processing = 20,

    Paid = 30,

    /// <summary>Refused or canceled: its commissions are available again.</summary>
    Rejected = 40
}

/// <summary>
/// A payout of an affiliate's approved commissions (asked for by the affiliate or created by the store). The store
/// transfers the money by itself and records it here; the bank details are copied from the affiliate when created.
/// </summary>
public class AffiliatePayout : EntityBase
{
    public AffiliatePayout()
    {
        CreatedOn = DateTimeOffset.UtcNow;
        LatestUpdatedOn = CreatedOn;
    }

    public long AffiliateId { get; set; }

    public Affiliate Affiliate { get; set; }

    /// <summary>Sum of <see cref="Commissions"/>.</summary>
    public decimal Amount { get; set; }

    public AffiliatePayoutStatus Status { get; set; } = AffiliatePayoutStatus.Requested;

    [StringLength(450)]
    public string BankName { get; set; }

    [StringLength(450)]
    public string AccountNumber { get; set; }

    [StringLength(450)]
    public string AccountHolder { get; set; }

    /// <summary>Bank transfer reference entered when paid.</summary>
    [StringLength(450)]
    public string TransactionReference { get; set; }

    /// <summary>Store note (reason of a rejection, transfer details), shown to the affiliate.</summary>
    [StringLength(1000)]
    public string Note { get; set; }

    /// <summary>Created by the store rather than asked for by the affiliate.</summary>
    public bool CreatedByStore { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset? PaidOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }

    public IList<AffiliateCommission> Commissions { get; set; } = [];
}

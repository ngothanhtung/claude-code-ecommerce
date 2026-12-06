using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Models;

/// <summary>
/// Affiliate link visits counted per affiliate, store-local day and traffic source (facebook, zalo, direct…): one row per
/// combination, so the reports never store individual visitors.
/// </summary>
public class AffiliateClickStat : EntityBase
{
    public long AffiliateId { get; set; }

    public Affiliate Affiliate { get; set; }

    public DateOnly Day { get; set; }

    /// <summary>Known channel key or the referring host, see <c>AffiliateService.ClickSource</c>.</summary>
    [StringLength(100)]
    public string Source { get; set; }

    public int Clicks { get; set; }
}

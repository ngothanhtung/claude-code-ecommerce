using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Models;

/// <summary>
/// A short link of an affiliate: <c>/go/{Code}</c> on a storefront redirects to <see cref="Path"/> with the affiliate's
/// parameter (and <see cref="Source"/> as <c>utm_source</c>), so it is easy to share or print as a QR code.
/// </summary>
public class AffiliateShortLink : EntityBase
{
    public AffiliateShortLink()
    {
        CreatedOn = DateTimeOffset.UtcNow;
    }

    public long AffiliateId { get; set; }

    public Affiliate Affiliate { get; set; }

    /// <summary>Lower-case letters and digits, unique.</summary>
    [Required]
    [StringLength(32)]
    public string Code { get; set; }

    /// <summary>Store page, root-relative ("/ao-thun?color=red"), without the affiliate parameters.</summary>
    [Required]
    [StringLength(2000)]
    public string Path { get; set; }

    /// <summary>The affiliate's label ("Bài Facebook 12/12").</summary>
    [StringLength(200)]
    public string Name { get; set; }

    /// <summary>Traffic source added as <c>utm_source</c>; null = none (the referrer decides).</summary>
    [StringLength(100)]
    public string Source { get; set; }

    /// <summary>Times the short link was opened (every redirect, not unique visitors).</summary>
    public int Clicks { get; set; }

    public DateTimeOffset? LastClickedOn { get; set; }

    public DateTimeOffset CreatedOn { get; set; }
}

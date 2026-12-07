using System;
using System.ComponentModel.DataAnnotations;

namespace VibeCommerce.Module.Core.BackOffice.ViewModels;

/// <summary>
/// An account of a storefront portal: a vendor user (seller portal <c>/vendor</c>) or a shipper (<c>/shipper</c>). These
/// accounts never sign in to the back office; the admin creates them, sets or emails the password and can lock them.
/// </summary>
public class PortalAccountForm
{
    public long Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(450)]
    public string FullName { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [EmailAddress]
    public string Email { get; set; }

    public string PhoneNumber { get; set; }

    /// <summary>Required for a new account unless <see cref="SendInvite"/>; on update, empty = keep the current password.</summary>
    public string Password { get; set; }

    /// <summary>New account without a password: emails a link to the portal's reset page to set one.</summary>
    public bool SendInvite { get; set; }

    /// <summary>False = cannot sign in (the portal session ends at its next security check).</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Vendor accounts: the seller they work for (required); ignored for shippers.</summary>
    public long? VendorId { get; set; }

    /// <summary>Read only.</summary>
    public DateTimeOffset? LastSignedInOn { get; set; }

    /// <summary>Read only: invited, no password set yet.</summary>
    public bool IsPendingInvite { get; set; }

    /// <summary>Read only.</summary>
    public DateTimeOffset CreatedOn { get; set; }
}

/// <summary>A row of a portal account list.</summary>
public record PortalAccountItem(long Id, string Email, string FullName, string PhoneNumber, bool IsActive, DateTimeOffset CreatedOn,
    DateTimeOffset? LastSignedInOn, bool IsPendingInvite, long? VendorId, string VendorName);

/// <summary>Search object of the portal account grids.</summary>
public class PortalAccountGridFilter
{
    /// <summary>Full name, email or phone.</summary>
    public string Search { get; set; }

    /// <summary>"active" and/or "inactive"; empty = both.</summary>
    public System.Collections.Generic.List<string> Status { get; set; } = [];
}

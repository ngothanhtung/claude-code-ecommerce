using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VibeCommerce.Module.Core.BackOffice.ViewModels;

/// <summary>A customer account in the back office (roles are not edited here: new accounts get the "customer" role).</summary>
public class CustomerForm
{
    public long Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string FullName { get; set; }

    /// <summary>The affiliate who referred the customer (tags their next orders).</summary>
    public long? AffiliateId { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [EmailAddress]
    public string Email { get; set; }

    public string PhoneNumber { get; set; }

    /// <summary>Required for a new account; on update, empty = keep the current password.</summary>
    public string Password { get; set; }

    /// <summary>Read only: a guest account (anonymous cart) rather than a registered customer.</summary>
    public bool IsGuest { get; set; }

    public IList<long> CustomerGroupIds { get; set; } = [];
}

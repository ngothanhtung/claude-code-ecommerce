using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Core.BackOffice.ViewModels;

public class UserForm
{
    public long Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string FullName { get; set; }

    public long? VendorId { get; set; }

    /// <summary>The affiliate who referred the customer (tags their next orders).</summary>
    public long? AffiliateId { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [EmailAddress]
    public string Email { get; set; }

    public string PhoneNumber { get; set; }

    public string Password { get; set; }

    public IList<long> RoleIds { get; set; } = [];
    public IList<long> CustomerGroupIds { get; set; } = [];
}

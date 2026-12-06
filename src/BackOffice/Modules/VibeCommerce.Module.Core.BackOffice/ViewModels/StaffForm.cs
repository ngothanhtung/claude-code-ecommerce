using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VibeCommerce.Module.Core.BackOffice.ViewModels;

/// <summary>A back-office staff account.</summary>
public class StaffForm
{
    public long Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(450)]
    public string FullName { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [EmailAddress]
    public string Email { get; set; }

    public string PhoneNumber { get; set; }

    /// <summary>Required for a new account; on update, empty = keep the current password.</summary>
    public string Password { get; set; }

    /// <summary>Staff roles (<c>Role.Scope = Staff</c>); at least one.</summary>
    public IList<long> RoleIds { get; set; } = [];

    /// <summary>False = cannot sign in (sessions end within a minute).</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Read only: the signed-in user's own account (cannot be disabled or deleted by themselves).</summary>
    public bool IsCurrentUser { get; set; }
}

/// <summary>Search object of POST api/staff/grid.</summary>
public class StaffGridFilter
{
    /// <summary>Full name or email.</summary>
    public string Search { get; set; }

    /// <summary>Staff holding any of these roles.</summary>
    public List<long> RoleIds { get; set; } = [];

    /// <summary>"active" and/or "inactive"; empty = both.</summary>
    public List<string> Status { get; set; } = [];

    /// <summary>Store-local day range of the account's creation (see GridFilter).</summary>
    public string Created { get; set; }
}

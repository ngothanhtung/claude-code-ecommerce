using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Models;

public class Role : IdentityRole<long>, IEntityWithTypedId<long>
{
    /// <summary>The account type holding this role: a customer never gets a staff role and vice versa.</summary>
    public AccountType Scope { get; set; } = AccountType.Staff;

    /// <summary>Seeded role the code relies on (admin, customer, guest, vendor): cannot be renamed or deleted.</summary>
    public bool IsSystem { get; set; }

    [StringLength(450)]
    public string Description { get; set; }

    public IList<UserRole> Users { get; set; } = [];
}

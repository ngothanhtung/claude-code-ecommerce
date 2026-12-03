using System.Collections.Generic;
using Microsoft.AspNetCore.Identity;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Models;

public class Role : IdentityRole<long>, IEntityWithTypedId<long>
{
    public IList<UserRole> Users { get; set; } = [];
}

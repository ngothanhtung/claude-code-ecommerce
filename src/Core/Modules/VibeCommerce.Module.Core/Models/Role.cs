using Microsoft.AspNetCore.Identity;
using VibeCommerce.Infrastructure.Models;
using System.Collections.Generic;

namespace VibeCommerce.Module.Core.Models
{
    public class Role : IdentityRole<long>, IEntityWithTypedId<long>
    {
        public IList<UserRole> Users { get; set; } = new List<UserRole>();
    }
}

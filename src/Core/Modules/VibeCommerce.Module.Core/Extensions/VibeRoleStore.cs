using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Extensions
{
    public class VibeRoleStore: RoleStore<Role, VibeDbContext, long, UserRole, IdentityRoleClaim<long>>
    {
        public VibeRoleStore(VibeDbContext context) : base(context)
        {
        }
    }
}

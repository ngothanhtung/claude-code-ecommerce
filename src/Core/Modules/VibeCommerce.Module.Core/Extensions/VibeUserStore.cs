using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Extensions
{
    public class VibeUserStore : UserStore<User, Role, VibeDbContext, long, IdentityUserClaim<long>, UserRole,
        IdentityUserLogin<long>,IdentityUserToken<long>, IdentityRoleClaim<long>>
    {
        public VibeUserStore(VibeDbContext context, IdentityErrorDescriber describer) : base(context, describer)
        {
        }
    }
}

using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Extensions;

/// <summary>Adds the account type (<see cref="AccountAudiences.ClaimType"/>) to every cookie and bearer token.</summary>
public class VibeUserClaimsPrincipalFactory(UserManager<User> userManager, RoleManager<Role> roleManager, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<User, Role>(userManager, roleManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(User user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(AccountAudiences.ClaimType, AccountTypes.Audience(user.AccountType)));
        return identity;
    }
}

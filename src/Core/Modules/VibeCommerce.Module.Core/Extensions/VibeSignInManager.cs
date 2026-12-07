using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Events;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Extensions;

public class VibeSignInManager<TUser>(UserManager<TUser> userManager,
    IHttpContextAccessor contextAccessor,
    IUserClaimsPrincipalFactory<TUser> claimsFactory,
    IOptions<IdentityOptions> optionsAccessor,
    ILogger<SignInManager<TUser>> logger,
    IAuthenticationSchemeProvider schemes,
    IUserConfirmation<TUser> confirmation,
    IDomainEventPublisher events,
    SignInAudience audience) : SignInManager<TUser>(userManager, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation) where TUser : class
{
    private readonly IDomainEventPublisher _events = events;
    private readonly SignInAudience _audience = audience;

    /// <summary>
    /// Every sign-in path (password, external login) goes through here: the account must be active, not deleted and of the
    /// type this sign-in is for: <see cref="SignInAudience"/> set by a portal's sign-in endpoint, else the host's default
    /// (staff in the back office, customers in the storefronts). A vendor or shipper therefore never signs in on the shop login.
    /// </summary>
    public override async Task<bool> CanSignInAsync(TUser user) =>
        (user is not User account || (AccountTypes.CanSignIn(account, GlobalConfiguration.HostKind)
            && account.AccountType == (_audience.Expected ?? AccountTypes.DefaultFor(GlobalConfiguration.HostKind))))
        && await base.CanSignInAsync(user);

    /// <summary>Cookie and refresh-token validation: a disabled account or one the host does not accept loses its session too.</summary>
    public override async Task<bool> ValidateSecurityStampAsync(TUser user, string securityStamp) =>
        (user is not User account || AccountTypes.CanSignIn(account, GlobalConfiguration.HostKind)) && await base.ValidateSecurityStampAsync(user, securityStamp);

    public override async Task SignInWithClaimsAsync(TUser user, AuthenticationProperties authenticationProperties, IEnumerable<Claim> additionalClaims)
    {
        await base.SignInWithClaimsAsync(user, authenticationProperties, additionalClaims);
        if (user is User account)
        {
            account.LastSignedInOn = DateTimeOffset.UtcNow;
            await UserManager.UpdateAsync(user);
        }

        var userId = await UserManager.GetUserIdAsync(user);
        await _events.Publish(new UserSignedIn { UserId = long.Parse(userId) });
    }
}

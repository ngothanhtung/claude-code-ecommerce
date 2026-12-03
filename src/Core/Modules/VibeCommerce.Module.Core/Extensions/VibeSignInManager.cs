using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VibeCommerce.Module.Core.Events;

namespace VibeCommerce.Module.Core.Extensions;

public class VibeSignInManager<TUser>(UserManager<TUser> userManager,
    IHttpContextAccessor contextAccessor,
    IUserClaimsPrincipalFactory<TUser> claimsFactory,
    IOptions<IdentityOptions> optionsAccessor,
    ILogger<SignInManager<TUser>> logger,
    IAuthenticationSchemeProvider schemes,
    IUserConfirmation<TUser> confirmation,
    IDomainEventPublisher events) : SignInManager<TUser>(userManager, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation) where TUser : class
{
    private readonly IDomainEventPublisher _events = events;

    public override async Task SignInWithClaimsAsync(TUser user, AuthenticationProperties authenticationProperties, IEnumerable<Claim> additionalClaims)
    {
        await base.SignInWithClaimsAsync(user, authenticationProperties, additionalClaims);
        var userId = await UserManager.GetUserIdAsync(user);
        await _events.Publish(new UserSignedIn { UserId = long.Parse(userId) });
    }
}

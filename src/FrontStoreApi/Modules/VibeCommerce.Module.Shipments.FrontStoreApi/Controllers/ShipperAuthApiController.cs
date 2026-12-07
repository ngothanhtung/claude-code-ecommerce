using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStore.Services;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Shipments.FrontStoreApi.Controllers;

/// <summary>Bearer sign-in of the shipper app: store/v1/shipper/auth/login | refresh | forgot-password | password.</summary>
[Route(Prefix + "/shipper/auth")]
[AccountAudience(AccountAudiences.Shipper)]
public class ShipperAuthApiController(
    SignInManager<User> signInManager,
    UserManager<User> userManager,
    SignInAudience signInAudience,
    IOptionsMonitor<BearerTokenOptions> bearerTokenOptions,
    IPortalAccountService portalAccounts,
    IConfiguration configuration) : PortalAuthApiControllerBase(signInManager, userManager, signInAudience, bearerTokenOptions, portalAccounts, configuration)
{
    protected override AccountType AccountType => AccountType.Shipper;

    protected override string StorefrontPath => AccountAudiences.PortalPath(AccountAudiences.Shipper);
}

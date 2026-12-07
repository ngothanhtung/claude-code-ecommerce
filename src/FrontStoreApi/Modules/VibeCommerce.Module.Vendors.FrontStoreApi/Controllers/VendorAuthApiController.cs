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

namespace VibeCommerce.Module.Vendors.FrontStoreApi.Controllers;

/// <summary>Bearer sign-in of the vendor app: store/v1/vendor/auth/login | refresh | forgot-password | password.</summary>
[Route(Prefix + "/vendor/auth")]
[AccountAudience(AccountAudiences.Vendor)]
public class VendorAuthApiController(
    SignInManager<User> signInManager,
    UserManager<User> userManager,
    SignInAudience signInAudience,
    IOptionsMonitor<BearerTokenOptions> bearerTokenOptions,
    IPortalAccountService portalAccounts,
    IConfiguration configuration) : PortalAuthApiControllerBase(signInManager, userManager, signInAudience, bearerTokenOptions, portalAccounts, configuration)
{
    protected override AccountType AccountType => AccountType.Vendor;

    protected override string StorefrontPath => AccountAudiences.PortalPath(AccountAudiences.Vendor);
}

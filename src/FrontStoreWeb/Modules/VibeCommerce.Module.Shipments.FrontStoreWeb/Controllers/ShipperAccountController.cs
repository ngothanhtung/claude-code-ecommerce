using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStore.Services;
using VibeCommerce.Module.Core.FrontStoreWeb.Controllers;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Shipments.FrontStoreWeb.Controllers;

/// <summary>Sign-in of the shipper portal: /shipper/login, /logout, /forgot-password, /reset-password, /password.</summary>
[Area("Shipments")]
[Route("shipper")]
[AccountAudience(AccountAudiences.Shipper)]
public class ShipperAccountController(
    SignInManager<User> signInManager,
    UserManager<User> userManager,
    SignInAudience signInAudience,
    IPortalAccountService portalAccounts,
    IStringLocalizerFactory localizerFactory) : PortalAccountControllerBase(signInManager, userManager, signInAudience, portalAccounts, localizerFactory)
{
    protected override AccountType AccountType => AccountType.Shipper;

    protected override PortalInfo Portal => ShipperPortal.Info;
}

using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Models;
using Xunit;

namespace VibeCommerce.Module.Core.Tests.Extensions;

/// <summary>
/// The storefront hosts accept customers, vendors and shippers, but each sign-in endpoint signs in one type only: the shop
/// login (no <see cref="SignInAudience.Expected"/>) customers, the vendor and shipper portals their own accounts.
/// </summary>
[Collection(nameof(GlobalConfiguration))]
public class SignInAudienceTests
{
    private static VibeSignInManager<User> Manager(SignInAudience audience)
    {
        var userManager = new Mock<UserManager<User>>(Mock.Of<IUserStore<User>>(), null, null, null, null, null, null, null, null);
        return new VibeSignInManager<User>(userManager.Object, Mock.Of<IHttpContextAccessor>(), Mock.Of<IUserClaimsPrincipalFactory<User>>(),
            Options.Create(new IdentityOptions()), NullLogger<SignInManager<User>>.Instance, Mock.Of<IAuthenticationSchemeProvider>(),
            Mock.Of<IUserConfirmation<User>>(), Mock.Of<IDomainEventPublisher>(), audience);
    }

    private static async Task<bool> CanSignIn(ModuleKind host, AccountType? expected, AccountType account, bool active = true)
    {
        var previous = GlobalConfiguration.HostKind;
        GlobalConfiguration.HostKind = host;
        try
        {
            return await Manager(new SignInAudience { Expected = expected }).CanSignInAsync(new User { AccountType = account, IsActive = active });
        }
        finally
        {
            GlobalConfiguration.HostKind = previous;
        }
    }

    [Theory]
    [InlineData(ModuleKind.FrontStoreWeb, AccountType.Customer, true)]
    [InlineData(ModuleKind.FrontStoreWeb, AccountType.Vendor, false)]
    [InlineData(ModuleKind.FrontStoreWeb, AccountType.Shipper, false)]
    [InlineData(ModuleKind.FrontStoreWeb, AccountType.Staff, false)]
    [InlineData(ModuleKind.FrontStoreApi, AccountType.Customer, true)]
    [InlineData(ModuleKind.FrontStoreApi, AccountType.Vendor, false)]
    [InlineData(ModuleKind.FrontStoreApi, AccountType.Shipper, false)]
    [InlineData(ModuleKind.BackOfficeApi, AccountType.Staff, true)]
    [InlineData(ModuleKind.BackOfficeApi, AccountType.Vendor, false)]
    [InlineData(ModuleKind.BackOfficeApi, AccountType.Shipper, false)]
    public async Task The_shop_login_signs_in_customers_and_the_back_office_staff(ModuleKind host, AccountType account, bool expected)
    {
        Assert.Equal(expected, await CanSignIn(host, null, account));
    }

    [Theory]
    [InlineData(AccountType.Vendor, AccountType.Vendor, true)]
    [InlineData(AccountType.Vendor, AccountType.Shipper, false)]
    [InlineData(AccountType.Vendor, AccountType.Customer, false)]
    [InlineData(AccountType.Vendor, AccountType.Staff, false)]
    [InlineData(AccountType.Shipper, AccountType.Shipper, true)]
    [InlineData(AccountType.Shipper, AccountType.Vendor, false)]
    [InlineData(AccountType.Shipper, AccountType.Customer, false)]
    public async Task A_portal_login_signs_in_its_own_accounts_only(AccountType portal, AccountType account, bool expected)
    {
        Assert.Equal(expected, await CanSignIn(ModuleKind.FrontStoreWeb, portal, account));
        Assert.Equal(expected, await CanSignIn(ModuleKind.FrontStoreApi, portal, account));
    }

    [Fact]
    public async Task Locked_portal_accounts_and_portal_logins_in_the_back_office_are_refused()
    {
        Assert.False(await CanSignIn(ModuleKind.FrontStoreWeb, AccountType.Shipper, AccountType.Shipper, active: false));
        // The back office never accepts portal accounts, even if something asked for them.
        Assert.False(await CanSignIn(ModuleKind.BackOfficeApi, AccountType.Vendor, AccountType.Vendor));
    }
}

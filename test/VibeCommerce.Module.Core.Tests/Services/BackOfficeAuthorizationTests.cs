using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;
using Xunit;
using VibeCommerce.Module.Core.Security;

namespace VibeCommerce.Module.Core.Tests.Services;

/// <summary>
/// The back office is closed to everyone but staff on every request, not only at sign-in: [Authorize], [RequirePermission]
/// and endpoints that declare nothing all need a staff account claim.
/// </summary>
public class BackOfficeAuthorizationTests
{
    private readonly IAuthorizationService _authorization;
    private readonly IAuthorizationPolicyProvider _policies;

    public BackOfficeAuthorizationTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        new BackOffice.ModuleInitializer().ConfigureServices(services);
        // Grant every permission, so only the account type decides.
        var permissions = new Mock<IPermissionService>();
        permissions.Setup(x => x.HasAny(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<string>>())).ReturnsAsync(true);
        services.AddScoped(_ => permissions.Object);
        var provider = services.BuildServiceProvider().CreateScope().ServiceProvider;
        _authorization = provider.GetRequiredService<IAuthorizationService>();
        _policies = provider.GetRequiredService<IAuthorizationPolicyProvider>();
    }

    private static ClaimsPrincipal Anonymous() => new(new ClaimsIdentity());

    /// <summary>Signed in with the admin role; <paramref name="audience"/> null = a session without the account claim.</summary>
    private static ClaimsPrincipal SignedIn(string audience)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, "5"), new(ClaimTypes.Role, PermissionService.AdminRole) };
        if (audience != null)
        {
            claims.Add(new Claim(AccountAudiences.ClaimType, audience));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Identity.Application"));
    }

    private async Task<bool[]> Check(ClaimsPrincipal user)
    {
        var policies = new[]
        {
            await _policies.GetDefaultPolicyAsync(),
            await _policies.GetFallbackPolicyAsync(),
            await _policies.GetPolicyAsync(PermissionNames.PolicyPrefix + "orders.manage")
        };
        var results = new bool[policies.Length];
        for (var i = 0; i < policies.Length; i++)
        {
            Assert.NotNull(policies[i]);
            results[i] = (await _authorization.AuthorizeAsync(user, policies[i]!)).Succeeded;
        }

        return results;
    }

    [Fact]
    public async Task Staff_pass_every_back_office_policy()
    {
        Assert.All(await Check(SignedIn(AccountAudiences.Staff)), Assert.True);
    }

    [Theory]
    [InlineData(AccountAudiences.Customer)]
    [InlineData(AccountAudiences.Vendor)]
    [InlineData(AccountAudiences.Shipper)]
    [InlineData(null)]
    public async Task Other_accounts_are_refused_even_with_the_admin_role(string audience)
    {
        Assert.All(await Check(SignedIn(audience)), Assert.False);
    }

    [Fact]
    public async Task Visitors_are_refused()
    {
        Assert.All(await Check(Anonymous()), Assert.False);
    }
}

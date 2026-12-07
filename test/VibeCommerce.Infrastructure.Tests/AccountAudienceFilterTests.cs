using System.Collections.Generic;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Infrastructure.Web;
using Xunit;

namespace VibeCommerce.Infrastructure.Tests;

public class AccountAudienceFilterTests
{
    private static ClaimsPrincipal Anonymous() => new(new ClaimsIdentity());

    /// <summary>Signed in; <paramref name="audience"/> null = an older customer session without the claim.</summary>
    private static ClaimsPrincipal SignedIn(string audience)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, "5") };
        if (audience != null)
        {
            claims.Add(new Claim(AccountAudiences.ClaimType, audience));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
    }

    private static IActionResult Run(ClaimsPrincipal user, string method, string path, params object[] metadata)
    {
        var http = new DefaultHttpContext { User = user };
        http.Request.Method = method;
        http.Request.PathBase = "/en";
        http.Request.Path = path;
        var action = new ActionDescriptor { EndpointMetadata = [.. metadata] };
        var context = new AuthorizationFilterContext(new ActionContext(http, new RouteData(), action), []);
        new AccountAudienceFilter().OnAuthorization(context);
        return context.Result;
    }

    private static void AssertForbidden(IActionResult result)
    {
        var forbidden = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, forbidden.StatusCode);
        Assert.Equal(AccountAudienceFilter.NotAllowedCode, Assert.IsType<ProblemDetails>(forbidden.Value).Extensions["code"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(AccountAudiences.Customer)]
    public void Visitors_and_customers_use_the_shop(string audience)
    {
        Assert.Null(Run(Anonymous(), "GET", "/cart"));
        Assert.Null(Run(SignedIn(audience), "GET", "/cart"));
        Assert.Null(Run(SignedIn(audience), "POST", "/api/cart/items"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(AccountAudiences.Customer)]
    public void A_customer_on_a_portal_endpoint_is_left_to_the_portal_policy(string audience)
    {
        Assert.Null(Run(SignedIn(audience), "GET", "/vendor/orders", new AccountAudienceAttribute(AccountAudiences.Vendor)));
    }

    [Theory]
    [InlineData(AccountAudiences.Vendor, "/en/vendor")]
    [InlineData(AccountAudiences.Shipper, "/en/shipper")]
    public void Portal_accounts_opening_shop_pages_go_to_their_portal(string audience, string home)
    {
        var redirect = Assert.IsType<RedirectResult>(Run(SignedIn(audience), "GET", "/checkout"));
        Assert.Equal(home, redirect.Url);
    }

    [Theory]
    [InlineData(AccountAudiences.Vendor)]
    [InlineData(AccountAudiences.Shipper)]
    public void Portal_accounts_cannot_change_or_read_customer_data(string audience)
    {
        AssertForbidden(Run(SignedIn(audience), "POST", "/cart/add-item"));
        AssertForbidden(Run(SignedIn(audience), "GET", "/api/countries/1/states-provinces"));
        AssertForbidden(Run(SignedIn(audience), "GET", "/store/v1/cart", new ApiControllerAttribute()));
    }

    [Fact]
    public void A_portal_account_never_reaches_the_other_portal()
    {
        var redirect = Assert.IsType<RedirectResult>(Run(SignedIn(AccountAudiences.Vendor), "GET", "/shipper", new AccountAudienceAttribute(AccountAudiences.Shipper)));
        Assert.Equal("/en/vendor", redirect.Url);
        AssertForbidden(Run(SignedIn(AccountAudiences.Shipper), "GET", "/store/v1/vendor/orders",
            new ApiControllerAttribute(), new AccountAudienceAttribute(AccountAudiences.Vendor)));
        AssertForbidden(Run(SignedIn(AccountAudiences.Shipper), "POST", "/vendor/logout", new AccountAudienceAttribute(AccountAudiences.Vendor)));
    }

    [Theory]
    [InlineData(AccountAudiences.Vendor)]
    [InlineData(AccountAudiences.Shipper)]
    public void Portal_accounts_use_their_own_portal(string audience)
    {
        Assert.Null(Run(SignedIn(audience), "GET", $"/{audience}", new AccountAudienceAttribute(audience)));
        Assert.Null(Run(SignedIn(audience), "POST", $"/store/v1/{audience}/x", new ApiControllerAttribute(), new AccountAudienceAttribute(audience)));
    }

    [Fact]
    public void The_innermost_audience_wins_and_allow_any_account_opens_an_endpoint()
    {
        // Controller for vendors, action for shippers.
        Assert.Null(Run(SignedIn(AccountAudiences.Shipper), "GET", "/x",
            new AccountAudienceAttribute(AccountAudiences.Vendor), new AccountAudienceAttribute(AccountAudiences.Shipper)));
        Assert.Null(Run(SignedIn(AccountAudiences.Vendor), "GET", "/Home/Error", new AllowAnyAccountAttribute()));
    }

    [Fact]
    public void Staff_sessions_get_nothing_on_the_storefront()
    {
        // Staff never sign in here; a forged or leftover staff claim gets no portal and no shop either.
        AssertForbidden(Run(SignedIn(AccountAudiences.Staff), "POST", "/cart/add-item"));
        AssertForbidden(Run(SignedIn(AccountAudiences.Staff), "GET", "/vendor", new AccountAudienceAttribute(AccountAudiences.Vendor)));
    }
}

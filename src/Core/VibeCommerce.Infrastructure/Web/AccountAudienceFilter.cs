using System;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using VibeCommerce.Infrastructure.Security;

namespace VibeCommerce.Infrastructure.Web;

/// <summary>
/// Global filter of the storefront hosts: a signed-in vendor or shipper account only reaches the endpoints of its own portal
/// (<see cref="AccountAudienceAttribute"/>) and the few marked <see cref="AllowAnyAccountAttribute"/>; customer endpoints
/// (shop, cart, checkout, account pages, the customer API) and the other portal answer 403, or send a page request to the
/// account's portal. Customers are kept out of the portals by the portals' policies. Default-deny: a new customer endpoint
/// needs no attribute to stay closed to portal accounts.
/// </summary>
public sealed class AccountAudienceFilter : IAuthorizationFilter
{
    public const string NotAllowedCode = "account-type-not-allowed";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var audience = AccountAudiences.Of(context.HttpContext.User);
        if (audience == null)
        {
            return;
        }

        var metadata = context.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<AllowAnyAccountAttribute>().Any())
        {
            return;
        }

        // The innermost declaration wins (an action may belong to another audience than its controller).
        var endpointAudience = metadata.OfType<AccountAudienceAttribute>().LastOrDefault()?.Audience;
        if (endpointAudience == audience || (endpointAudience == null && audience == AccountAudiences.Customer))
        {
            return;
        }

        if (audience == AccountAudiences.Customer)
        {
            // A customer on a portal endpoint: its policy decides ([AllowAnonymous] sign-in pages stay open).
            return;
        }

        context.Result = Deny(context, audience);
    }

    private static IActionResult Deny(AuthorizationFilterContext context, string audience)
    {
        var request = context.HttpContext.Request;
        var isPage = (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
            && !request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            && !context.ActionDescriptor.EndpointMetadata.OfType<ApiControllerAttribute>().Any();
        if (isPage && AccountAudiences.PortalPath(audience) is { } home)
        {
            return new RedirectResult(request.PathBase + home);
        }

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = "This account cannot use this endpoint."
        };
        problem.Extensions["code"] = NotAllowedCode;
        return new ObjectResult(problem) { StatusCode = StatusCodes.Status403Forbidden, ContentTypes = { "application/problem+json" } };
    }
}

using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.FrontStoreApi.Controllers;

/// <summary>
/// Affiliate links: when a shopper arrives through <c>?affiliateid=12</c> or <c>?affiliate=friendly-name</c>, the client
/// sends it here for the signed-in customer or the guest (X-Guest-Token); every later order of that shopper is tagged with
/// the affiliate. No guest is created here: a client without a shopper yet keeps the link and sends it once it has one
/// (a guest's affiliate moves to the account at sign-in or registration).
/// </summary>
[Route(Prefix + "/affiliates")]
public class AffiliatesApiController(IAffiliateService affiliateService, IWorkContext workContext) : StoreApiControllerBase
{
    private readonly IAffiliateService _affiliateService = affiliateService;
    private readonly IWorkContext _workContext = workContext;

    public class TrackRequest
    {
        /// <summary>The <c>affiliateid</c> query value.</summary>
        public long? AffiliateId { get; set; }

        /// <summary>The <c>affiliate</c> query value (friendly name).</summary>
        public string Affiliate { get; set; }
    }

    /// <summary>
    /// Makes the affiliate the shopper's referrer (the latest link wins). 204; 422 <c>affiliate-not-found</c> (unknown or
    /// inactive affiliate), <c>shopper-required</c> (neither a bearer token nor a guest token).
    /// </summary>
    [HttpPost("track")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Track(TrackRequest request)
    {
        var affiliate = await _affiliateService.FindActive(AffiliateLink.From(request.AffiliateId, request.Affiliate));
        if (affiliate == null)
        {
            return Failure("affiliate-not-found", "This affiliate link is not valid.");
        }

        var shopper = await _workContext.FindCurrentUser();
        if (shopper == null)
        {
            return Failure("shopper-required", "Sign in or send the X-Guest-Token of a guest first.");
        }

        await _affiliateService.AssignToCustomer(shopper.Id, affiliate.Id);
        return NoContent();
    }
}

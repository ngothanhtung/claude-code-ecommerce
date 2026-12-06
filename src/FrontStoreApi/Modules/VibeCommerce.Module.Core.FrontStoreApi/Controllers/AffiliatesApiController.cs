using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.FrontStoreApi.Controllers;

/// <summary>
/// Affiliate links: when a shopper arrives through <c>?affiliateid=12</c> or <c>?affiliate=friendly-name</c>, the client
/// reports the visit (<c>clicks</c>) and sends the link to <c>track</c> for the signed-in customer or the guest
/// (X-Guest-Token); orders of that shopper inside the attribution window are the affiliate's. No guest is created here:
/// a client without a shopper yet keeps the link and sends it once it has one (a guest's affiliate moves to the account
/// at sign-in or registration).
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

        /// <summary>When the shopper followed the link, if the client kept it for a while (default now; never in the future).</summary>
        public DateTimeOffset? FollowedOn { get; set; }
    }

    public class ClickRequest
    {
        public long? AffiliateId { get; set; }

        public string Affiliate { get; set; }

        /// <summary>The page that linked to the store (document.referrer or the Referer header), if any.</summary>
        public string Referrer { get; set; }

        /// <summary>The <c>utm_source</c> query value, if any (wins over the referrer).</summary>
        public string UtmSource { get; set; }
    }

    /// <summary>
    /// Makes the affiliate the shopper's referrer (the latest link wins) and starts the attribution window. 204; 422
    /// <c>affiliate-not-found</c> (unknown or inactive affiliate), <c>shopper-required</c> (neither a bearer token nor a guest token).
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

        var now = DateTimeOffset.UtcNow;
        var followedOn = request.FollowedOn is { } on && on < now ? on : now;
        await _affiliateService.AssignToCustomer(shopper.Id, affiliate.Id, followedOn);
        return NoContent();
    }

    /// <summary>
    /// Counts a visit through an affiliate link (the client sends it once per visitor, affiliate and day; no shopper
    /// needed). 204; 422 <c>affiliate-not-found</c>.
    /// </summary>
    [HttpPost("clicks")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Click(ClickRequest request)
    {
        var affiliate = await _affiliateService.FindActive(AffiliateLink.From(request.AffiliateId, request.Affiliate));
        if (affiliate == null)
        {
            return Failure("affiliate-not-found", "This affiliate link is not valid.");
        }

        await _affiliateService.RecordClick(affiliate.Id, AffiliateService.ClickSource(request.Referrer, request.UtmSource));
        return NoContent();
    }

    public record ShortLinkTarget(string Url);

    /// <summary>
    /// Opens a short link <c>/go/{code}</c> (counts it): <c>url</c> is the root-relative store page with the affiliate
    /// parameter (and <c>utm_source</c>), for the client to redirect to; it then tracks the visit like any affiliate link.
    /// 404 when the code is unknown or its affiliate is not active.
    /// </summary>
    [HttpGet("short-links/{code}")]
    [ProducesResponseType<ShortLinkTarget>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> OpenShortLink(string code)
    {
        var url = await _affiliateService.OpenShortLink(code);
        return url == null ? NotFound() : Ok(new ShortLinkTarget(url));
    }
}

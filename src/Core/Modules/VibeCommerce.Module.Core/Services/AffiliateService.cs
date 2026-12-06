using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Helpers;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Services;

/// <summary>An affiliate link read from a URL: <c>?affiliateid=12</c> or <c>?affiliate=friendly-name</c>.</summary>
public sealed record AffiliateLink(long? Id, string FriendlyName)
{
    public const string IdParameter = "affiliateid";
    public const string NameParameter = "affiliate";

    /// <summary>The link in a query string (parameter names are case-insensitive), or null.</summary>
    public static AffiliateLink Read(IQueryCollection query)
    {
        if (long.TryParse(query[IdParameter].ToString(), out var id) && id > 0)
        {
            return new AffiliateLink(id, null);
        }

        var name = AffiliateService.NormalizeFriendlyName(query[NameParameter].ToString());
        return name == null ? null : new AffiliateLink(null, name);
    }

    /// <summary>From an id and/or a friendly name (API input); null when both are empty.</summary>
    public static AffiliateLink From(long? id, string friendlyName)
    {
        if (id is > 0)
        {
            return new AffiliateLink(id, null);
        }

        var name = AffiliateService.NormalizeFriendlyName(friendlyName);
        return name == null ? null : new AffiliateLink(null, name);
    }
}

/// <summary>Affiliate lookups and the assignment of customers to affiliates (storefronts, Store API, orders).</summary>
public interface IAffiliateService
{
    /// <summary>The active, not deleted affiliate a link points to, or null.</summary>
    Task<Affiliate> FindActive(AffiliateLink link);

    /// <summary><paramref name="affiliateId"/> when that affiliate is active and not deleted (what an order is tagged with).</summary>
    Task<long?> ActiveAffiliateId(long? affiliateId);

    /// <summary>Makes the affiliate the customer's referrer (the last link followed wins); false when already so.</summary>
    Task<bool> AssignToCustomer(long userId, long affiliateId);
}

public class AffiliateService(IRepository<Affiliate> affiliateRepository, IRepository<User> userRepository) : IAffiliateService
{
    private readonly IRepository<Affiliate> _affiliateRepository = affiliateRepository;
    private readonly IRepository<User> _userRepository = userRepository;

    /// <summary>
    /// Lower-case, URL-safe form of a friendly name ("Blog Mẹ Bỉm" → "blog-me-bim"), at most 200 characters; null when nothing is left.
    /// </summary>
    public static string NormalizeFriendlyName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        // ToUrlFriendly keeps letters and digits (diacritics removed) and falls back to a GUID when there are none.
        if (!value.Any(char.IsLetterOrDigit))
        {
            return null;
        }

        var name = value.Trim().ToUrlFriendly().Trim('-', '_');
        return name.Length == 0 ? null : name;
    }

    public Task<Affiliate> FindActive(AffiliateLink link)
    {
        if (link == null)
        {
            return Task.FromResult<Affiliate>(null);
        }

        var query = _affiliateRepository.Query().Where(x => x.IsActive && !x.IsDeleted);
        query = link.Id.HasValue ? query.Where(x => x.Id == link.Id.Value) : query.Where(x => x.FriendlyUrlName == link.FriendlyName);
        return query.FirstOrDefaultAsync();
    }

    public async Task<long?> ActiveAffiliateId(long? affiliateId)
    {
        if (!affiliateId.HasValue)
        {
            return null;
        }

        var active = await _affiliateRepository.Query().AnyAsync(x => x.Id == affiliateId.Value && x.IsActive && !x.IsDeleted);
        return active ? affiliateId : null;
    }

    public async Task<bool> AssignToCustomer(long userId, long affiliateId)
    {
        // Through the tracked entity, so a user the request already loaded (IWorkContext, checkout.Customer) sees the change.
        var user = await _userRepository.Query().FirstOrDefaultAsync(x => x.Id == userId);
        if (user == null || user.AffiliateId == affiliateId)
        {
            return false;
        }

        user.AffiliateId = affiliateId;
        await _userRepository.SaveChangesAsync();
        return true;
    }
}

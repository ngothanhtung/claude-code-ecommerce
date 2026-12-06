using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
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

    /// <summary>
    /// <paramref name="path"/> (root-relative, may have a query) with the affiliate parameter <paramref name="parameter"/>=<paramref name="value"/>
    /// and <c>utm_source</c> when <paramref name="source"/> is given; any other affiliate parameter in the path is dropped.
    /// </summary>
    public static string AppendTo(string path, string parameter, string value, string source = null)
    {
        var (basePath, pairs, fragment) = Split(path, dropUtmSource: !string.IsNullOrEmpty(source));
        pairs.Add($"{parameter}={Uri.EscapeDataString(value)}");
        if (!string.IsNullOrEmpty(source))
        {
            pairs.Add($"utm_source={Uri.EscapeDataString(source)}");
        }

        return $"{basePath}?{string.Join('&', pairs)}{fragment}";
    }

    /// <summary><paramref name="path"/> without the affiliate parameters.</summary>
    public static string Strip(string path)
    {
        var (basePath, pairs, fragment) = Split(path, dropUtmSource: false);
        return pairs.Count == 0 ? basePath + fragment : $"{basePath}?{string.Join('&', pairs)}{fragment}";
    }

    private static (string BasePath, List<string> Pairs, string Fragment) Split(string path, bool dropUtmSource)
    {
        var hashIndex = path.IndexOf('#');
        var fragment = hashIndex >= 0 ? path[hashIndex..] : "";
        var withoutFragment = hashIndex >= 0 ? path[..hashIndex] : path;
        var queryIndex = withoutFragment.IndexOf('?');
        var basePath = queryIndex >= 0 ? withoutFragment[..queryIndex] : withoutFragment;
        var pairs = queryIndex < 0 ? [] : withoutFragment[(queryIndex + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(p =>
            {
                var key = Uri.UnescapeDataString(p.Split('=')[0]);
                return !key.Equals(IdParameter, StringComparison.OrdinalIgnoreCase) && !key.Equals(NameParameter, StringComparison.OrdinalIgnoreCase)
                    && !(dropUtmSource && key.Equals("utm_source", StringComparison.OrdinalIgnoreCase));
            }).ToList();
        return (basePath, pairs, fragment);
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

/// <summary>Affiliate lookups, link visits and the assignment of customers to affiliates (storefronts, Store API, orders).</summary>
public interface IAffiliateService
{
    AffiliateSettings Settings { get; }

    /// <summary>The active, not deleted affiliate a link points to, or null.</summary>
    Task<Affiliate> FindActive(AffiliateLink link);

    /// <summary>
    /// The affiliate a new order of <paramref name="customer"/> is tagged with: the customer's referrer when it is active,
    /// is not the customer's own affiliate account and the link was followed inside the attribution window; else null.
    /// </summary>
    Task<long?> AffiliateForOrder(User customer);

    /// <summary>
    /// Makes the affiliate the customer's referrer (the last link followed wins) and restarts the attribution window
    /// (<paramref name="followedOn"/>, default now). Ignored for the affiliate's own account. True when the referrer changed.
    /// </summary>
    Task<bool> AssignToCustomer(long userId, long affiliateId, DateTimeOffset? followedOn = null);

    /// <summary>Counts one visit through the affiliate's link for today (store-local) and the traffic source.</summary>
    Task RecordClick(long affiliateId, string source);

    /// <summary>
    /// Where a short link <c>/go/{code}</c> leads (root-relative URL with the affiliate parameter, counting the open), or
    /// null when the code is unknown or its affiliate is not active.
    /// </summary>
    Task<string> OpenShortLink(string code);
}

public class AffiliateService(IRepository<Affiliate> affiliateRepository, IRepository<User> userRepository,
    IRepository<AffiliateClickStat> clickRepository, IRepository<AffiliateShortLink> shortLinkRepository, IConfiguration configuration) : IAffiliateService
{
    private const int MaxSourceLength = 100;

    /// <summary>Referring hosts grouped into one channel (host or any subdomain of it).</summary>
    private static readonly (string Host, string Source)[] KnownSources =
    [
        ("facebook.com", "facebook"), ("fb.com", "facebook"), ("fb.me", "facebook"), ("messenger.com", "facebook"),
        ("zalo.me", "zalo"), ("zaloapp.com", "zalo"),
        ("tiktok.com", "tiktok"),
        ("youtube.com", "youtube"), ("youtu.be", "youtube"),
        ("instagram.com", "instagram"),
        ("threads.net", "threads"),
        ("x.com", "x"), ("twitter.com", "x"), ("t.co", "x"),
        ("google.com", "google"), ("google.com.vn", "google"),
        ("bing.com", "bing"),
        ("coccoc.com", "coccoc")
    ];

    private readonly IRepository<Affiliate> _affiliateRepository = affiliateRepository;
    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IRepository<AffiliateClickStat> _clickRepository = clickRepository;
    private readonly IRepository<AffiliateShortLink> _shortLinkRepository = shortLinkRepository;
    private readonly IConfiguration _configuration = configuration;

    public AffiliateSettings Settings => AffiliateSettings.Read(_configuration);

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

    /// <summary>A source name given by hand (<c>utm_source</c>): lower-case letters, digits, - _ . (at most 100); null when nothing is left.</summary>
    public static string NormalizeSource(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var source = new string([.. value.Trim().ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.')]);
        return source.Length == 0 ? null : source.Length > MaxSourceLength ? source[..MaxSourceLength] : source;
    }

    /// <summary>
    /// The traffic source of a visit: <paramref name="utmSource"/> when given (lower-case), else a known channel of the
    /// referring URL (facebook, zalo, tiktok…), its host without "www.", or "direct" without a referrer (or the store itself).
    /// </summary>
    public static string ClickSource(string referrer, string utmSource = null, string storeHost = null)
    {
        var utm = NormalizeSource(utmSource);
        if (utm != null)
        {
            return utm;
        }

        if (string.IsNullOrWhiteSpace(referrer) || !Uri.TryCreate(referrer.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return "direct";
        }

        var host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www."))
        {
            host = host[4..];
        }

        if (!string.IsNullOrEmpty(storeHost) && string.Equals(host, storeHost.ToLowerInvariant().Replace("www.", ""), StringComparison.Ordinal))
        {
            return "direct";
        }

        foreach (var (known, source) in KnownSources)
        {
            if (host == known || host.EndsWith("." + known, StringComparison.Ordinal))
            {
                return source;
            }
        }

        return host.Length > MaxSourceLength ? host[..MaxSourceLength] : host;
    }

    public Task<Affiliate> FindActive(AffiliateLink link)
    {
        if (link == null)
        {
            return Task.FromResult<Affiliate>(null);
        }

        var query = _affiliateRepository.Query().Where(x => x.Status == AffiliateStatus.Active && !x.IsDeleted);
        query = link.Id.HasValue ? query.Where(x => x.Id == link.Id.Value) : query.Where(x => x.FriendlyUrlName == link.FriendlyName);
        return query.FirstOrDefaultAsync();
    }

    public async Task<long?> AffiliateForOrder(User customer)
    {
        if (customer?.AffiliateId == null || !Settings.InWindow(customer.AffiliateAssignedOn, DateTimeOffset.UtcNow))
        {
            return null;
        }

        var affiliateId = customer.AffiliateId.Value;
        var usable = await _affiliateRepository.Query()
            .AnyAsync(x => x.Id == affiliateId && x.Status == AffiliateStatus.Active && !x.IsDeleted && x.UserId != customer.Id);
        return usable ? affiliateId : null;
    }

    public async Task<bool> AssignToCustomer(long userId, long affiliateId, DateTimeOffset? followedOn = null)
    {
        // An affiliate cannot refer itself.
        var ownerId = await _affiliateRepository.Query().Where(x => x.Id == affiliateId).Select(x => x.UserId).FirstOrDefaultAsync();
        if (ownerId == userId)
        {
            return false;
        }

        // Through the tracked entity, so a user the request already loaded (IWorkContext, checkout.Customer) sees the change.
        var user = await _userRepository.Query().FirstOrDefaultAsync(x => x.Id == userId);
        if (user == null)
        {
            return false;
        }

        var changed = user.AffiliateId != affiliateId;
        var on = followedOn ?? DateTimeOffset.UtcNow;
        if (!changed && user.AffiliateAssignedOn >= on)
        {
            return false;
        }

        user.AffiliateId = affiliateId;
        user.AffiliateAssignedOn = on;
        await _userRepository.SaveChangesAsync();
        return changed;
    }

    public async Task RecordClick(long affiliateId, string source)
    {
        var day = StoreTime.Today;
        source = string.IsNullOrWhiteSpace(source) ? "direct" : source.Length > MaxSourceLength ? source[..MaxSourceLength] : source;
        if (await Increment(affiliateId, day, source) > 0)
        {
            return;
        }

        var row = new AffiliateClickStat { AffiliateId = affiliateId, Day = day, Source = source, Clicks = 1 };
        _clickRepository.Add(row);
        try
        {
            await _clickRepository.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Another request created the row first.
            _clickRepository.Remove(row);
            await Increment(affiliateId, day, source);
        }
    }

    public async Task<string> OpenShortLink(string code)
    {
        code = NormalizeShortCode(code);
        if (code == null)
        {
            return null;
        }

        var link = await _shortLinkRepository.Query()
            .Where(x => x.Code == code && x.Affiliate.Status == AffiliateStatus.Active && !x.Affiliate.IsDeleted)
            .Select(x => new { x.Id, x.Path, x.Source, x.AffiliateId, x.Affiliate.FriendlyUrlName })
            .FirstOrDefaultAsync();
        if (link == null)
        {
            return null;
        }

        var now = DateTimeOffset.UtcNow;
        await _shortLinkRepository.Query().Where(x => x.Id == link.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Clicks, x => x.Clicks + 1).SetProperty(x => x.LastClickedOn, now));
        return link.FriendlyUrlName != null
            ? AffiliateLink.AppendTo(link.Path, AffiliateLink.NameParameter, link.FriendlyUrlName, link.Source)
            : AffiliateLink.AppendTo(link.Path, AffiliateLink.IdParameter, link.AffiliateId.ToString(), link.Source);
    }

    /// <summary>Lower-case code of letters and digits (at most 32), or null.</summary>
    public static string NormalizeShortCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var value = code.Trim().ToLowerInvariant();
        return value.Length <= 32 && value.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9') ? value : null;
    }

    /// <summary>
    /// A root-relative store path from what an affiliate pasted (an absolute URL on <paramref name="storeHost"/> when given,
    /// or a path), without the affiliate parameters; null when it leaves the store or is not a page path.
    /// </summary>
    public static string NormalizeStorePath(string input, string storeHost = null)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var value = input.Trim();
        if (Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            if (storeHost == null || !string.Equals(uri.Host, storeHost, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            value = uri.PathAndQuery + uri.Fragment;
        }

        if (!value.StartsWith('/') || value.StartsWith("//") || value.StartsWith("/\\") || value.Contains('\\') || value.Length > 2000
            || value.Any(char.IsControl))
        {
            return null;
        }

        // Drop the affiliate parameters the affiliate may have pasted with the URL.
        return AffiliateLink.Strip(value);
    }

    private Task<int> Increment(long affiliateId, DateOnly day, string source) =>
        _clickRepository.Query()
            .Where(x => x.AffiliateId == affiliateId && x.Day == day && x.Source == source)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Clicks, x => x.Clicks + 1));
}

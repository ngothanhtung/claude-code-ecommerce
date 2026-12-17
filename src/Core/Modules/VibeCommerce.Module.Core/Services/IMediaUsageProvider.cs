using System.Collections.Generic;
using System.Threading.Tasks;

namespace VibeCommerce.Module.Core.Services;

/// <summary>
/// A record whose rich text shows a library image. <see cref="Kind"/> is a stable key the admin app labels and links
/// ("product", "page", "news", "widget", "translation"…); <see cref="Deleted"/> = the record is soft-deleted (it can
/// still be restored, so it keeps the image).
/// </summary>
public sealed record MediaUsage(string Kind, long Id, string Title, bool Deleted = false);

/// <summary>
/// Finds where a library image is used, so it is never deleted while some content shows it. Every core module that
/// stores editor HTML registers one (Core: widgets, translations, settings, affiliates; Catalog, Cms, News, Pricing,
/// Orders: their own tables). <paramref name="fileName"/> is the unique storage name (a GUID), so a plain substring
/// match of the stored HTML is exact.
/// </summary>
public interface IMediaUsageProvider
{
    Task<IReadOnlyList<MediaUsage>> FindUsages(string fileName);
}

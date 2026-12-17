using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Models;

/// <summary>
/// A content image of the back-office image library: inserted into rich-text fields (product descriptions, CMS pages,
/// news, widgets, notes…) through the editor's picker. Images owned by a field (product photos, category thumbnails,
/// widget banners) are <see cref="Media"/> rows of that record and never enter the library. The file lives in the
/// media storage under <see cref="FileName"/>; <see cref="Source"/> (the editor it was uploaded from, see
/// <see cref="MediaLibrarySources"/>) is fixed at upload. <see cref="CreatedById"/> has no foreign key (the row
/// outlives the account; the name is kept as written).
/// </summary>
public class MediaLibraryItem : EntityBase
{
    /// <summary>Unique name in the media storage (a new GUID + the original extension).</summary>
    [Required]
    [StringLength(450)]
    public string FileName { get; set; }

    [StringLength(450)]
    public string OriginalName { get; set; }

    [Required]
    [StringLength(450)]
    public string Title { get; set; }

    /// <summary>Alternative text written into the <c>alt</c> attribute when the image is inserted.</summary>
    [StringLength(450)]
    public string Alt { get; set; }

    [StringLength(100)]
    public string MimeType { get; set; }

    public long FileSize { get; set; }

    [Required]
    [StringLength(50)]
    public string Source { get; set; } = MediaLibrarySources.Library;

    public long? CreatedById { get; set; }

    [StringLength(450)]
    public string CreatedByName { get; set; }

    public DateTimeOffset CreatedOn { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>Where a library image was uploaded from (the admin app labels them; the picker of an editor shows its own source first).</summary>
public static class MediaLibrarySources
{
    /// <summary>Uploaded on the library page itself.</summary>
    public const string Library = "library";

    /// <summary>An editor that does not name its own source.</summary>
    public const string Editor = "editor";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Library, Editor, "products", "categories", "pages", "news", "widgets", "discounts", "affiliates", "returns"
    };
}

using System;
using System.Collections.Generic;

namespace VibeCommerce.Module.Core.BackOffice.ViewModels;

/// <summary>An image of the library. <see cref="Url"/> is root-relative (<c>/user-content/…</c>), the form editors insert.</summary>
public sealed record MediaLibraryItemVm(
    long Id,
    string Url,
    string FileName,
    string Title,
    string OriginalName,
    string Alt,
    string MimeType,
    long FileSize,
    string Source,
    string CreatedByName,
    DateTimeOffset CreatedOn);

public sealed record MediaLibraryPage(IReadOnlyList<MediaLibraryItemVm> Items, int Total);

/// <summary><c>GET api/media</c>: newest first. <see cref="Source"/> = one or more source keys, comma-separated (empty = all).</summary>
public class MediaLibraryQuery
{
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 24;

    public string Q { get; set; }

    public string Source { get; set; }
}

/// <summary>Only the name and alternative text change; the file and its source are fixed at upload.</summary>
public class MediaLibraryUpdateForm
{
    public string Title { get; set; }

    public string Alt { get; set; }
}

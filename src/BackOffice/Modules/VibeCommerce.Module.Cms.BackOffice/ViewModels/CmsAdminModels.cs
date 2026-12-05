using System;
using System.ComponentModel.DataAnnotations;

namespace VibeCommerce.Module.Cms.BackOffice.ViewModels;

public record MenuListItem(long Id, string Name, bool IsPublished, bool IsSystem);

public record PageListItem(
    long Id,
    string Name,
    string Slug,
    DateTimeOffset CreatedOn,
    bool IsPublished,
    long? PageCategoryId,
    string PageCategory,
    long? PageGroupId,
    string PageGroup,
    int DisplayOrder);

/// <summary>Page category row; <c>Path</c> = "Parent > Child" names, <c>Depth</c> 0 for root categories.</summary>
public record PageCategoryListItem(long Id, string Name, string Path, int Depth, string Slug, long? ParentId, int DisplayOrder, bool IsPublished, int PageCount);

public class PageCategoryForm
{
    public long Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(450)]
    public string Name { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(450)]
    public string Slug { get; set; }

    public string Description { get; set; }

    public long? ParentId { get; set; }

    public int DisplayOrder { get; set; }

    public bool IsPublished { get; set; } = true;

    [StringLength(450)]
    public string MetaTitle { get; set; }

    public string MetaDescription { get; set; }
}

public record PageGroupListItem(long Id, string Name, string Description, int DisplayOrder, int PageCount);

public class PageGroupForm
{
    public long Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(450)]
    public string Name { get; set; }

    public string Description { get; set; }

    public int DisplayOrder { get; set; }
}

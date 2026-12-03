using System;

namespace VibeCommerce.Module.News.BackOffice.ViewModels;

public record NewsCategoryListItem(long Id, string Name, string Slug, string MetaTitle, string MetaKeywords, string MetaDescription, string Description, int DisplayOrder, bool IsPublished, bool IsDeleted);

public record NewsItemListItem(long Id, string Name, string Slug, bool IsPublished, DateTimeOffset CreatedOn);

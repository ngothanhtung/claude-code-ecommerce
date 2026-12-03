using System;

namespace VibeCommerce.Module.Cms.BackOffice.ViewModels;

public record MenuListItem(long Id, string Name, bool IsPublished, bool IsSystem);

public record PageListItem(long Id, string Name, string Slug, DateTimeOffset CreatedOn, bool IsPublished);

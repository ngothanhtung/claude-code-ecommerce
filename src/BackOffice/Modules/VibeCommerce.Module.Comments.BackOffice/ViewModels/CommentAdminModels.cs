using System;

namespace VibeCommerce.Module.Comments.BackOffice.ViewModels;

public record RecentComment(long Id, string CommenterName, string EntityName, string EntitySlug, string CommentText, long? ParentId, string Status, DateTimeOffset CreatedOn);

public record CommentGridItem(long Id, string CommenterName, string CommentText, string EntityName, string EntitySlug, long? ParentId, string Type, string Status, DateTimeOffset CreatedOn);

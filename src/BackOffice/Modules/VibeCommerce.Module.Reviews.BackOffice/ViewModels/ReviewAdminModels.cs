using System;

namespace VibeCommerce.Module.Reviews.BackOffice.ViewModels;

public record ReviewListItem(long Id, string ReviewerName, string EntityName, string EntitySlug, int Rating, string Title, string Comment, string Status, DateTimeOffset CreatedOn);

public record ReplyListItem(long Id, string ReplierName, string EntityName, string EntitySlug, string ReviewTitle, string Comment, string Status, DateTimeOffset CreatedOn);

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Comments.BackOffice.ViewModels;
using VibeCommerce.Module.Comments.Data;
using VibeCommerce.Module.Comments.Models;

namespace VibeCommerce.Module.Comments.BackOffice.Services;

public interface ICommentAdminService
{
    /// <summary>The latest comments with a status (1–100, default 5).</summary>
    IList<RecentComment> GetRecent(CommentStatus status, int count);

    SmartTableResult<CommentGridItem> GetGrid(SmartTableParam param);

    /// <summary>Fails with <see cref="ResultErrors.NotFound"/>, or a message for an unknown status.</summary>
    Task<Result> ChangeStatus(long id, int statusId);
}

public class CommentAdminService(ICommentRepository commentRepository) : ICommentAdminService
{
    private readonly ICommentRepository _commentRepository = commentRepository;

    public IList<RecentComment> GetRecent(CommentStatus status, int count)
    {
        if (count <= 0 || count > 100)
        {
            count = 5;
        }

        return [.. _commentRepository.List()
            .Where(x => x.Status == status)
            .OrderByDescending(x => x.CreatedOn)
            .Take(count)
            .Select(x => new RecentComment(x.Id, x.CommenterName, x.EntityName, x.EntitySlug, x.CommentText, x.ParentId, x.Status.ToString(), x.CreatedOn))];
    }

    public SmartTableResult<CommentGridItem> GetGrid(SmartTableParam param)
    {
        var query = _commentRepository.List();

        var filter = param.ReadFilter<ModerationGridFilter>();
        if (filter.Id.HasValue)
        {
            query = query.Where(x => x.Id == filter.Id.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.EntityName))
        {
            query = query.Where(x => x.EntityName == filter.EntityName);
        }

        if (filter.Status.HasValue)
        {
            var status = (CommentStatus)filter.Status.Value;
            query = query.Where(x => x.Status == status);
        }

        if (filter.Statuses.Count > 0)
        {
            var statuses = filter.Statuses.Select(x => (CommentStatus)x).ToList();
            query = query.Where(x => statuses.Contains(x.Status));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var byAuthor = query.WhereContainsText(x => x.CommenterName, filter.Search).Select(x => x.Id);
            var byProduct = query.WhereContainsText(x => x.EntityName, filter.Search).Select(x => x.Id);
            query = query.Where(x => byAuthor.Contains(x.Id) || byProduct.Contains(x.Id));
        }

        query = query.WhereInDateRange(x => x.CreatedOn, filter.Created);

        return query.ToSmartTableResult(
            param,
            x => new CommentGridItem(x.Id, x.CommenterName, x.CommentText, x.EntityName, x.EntitySlug, x.ParentId,
                x.ParentId == null ? "Comment" : "Reply", x.Status.ToString(), x.CreatedOn));
    }

    public async Task<Result> ChangeStatus(long id, int statusId)
    {
        var comment = await _commentRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (comment == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (!Enum.IsDefined(typeof(CommentStatus), statusId))
        {
            return Result.Fail("unsupported comment status");
        }

        comment.Status = (CommentStatus)statusId;
        await _commentRepository.SaveChangesAsync();
        return Result.Ok();
    }
}

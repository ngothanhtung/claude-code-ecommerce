using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Reviews.BackOffice.ViewModels;
using VibeCommerce.Module.Reviews.Data;
using VibeCommerce.Module.Reviews.Models;

namespace VibeCommerce.Module.Reviews.BackOffice.Services;

/// <summary>Moderation of product reviews and of the replies to them.</summary>
public interface IReviewAdminService
{
    /// <summary>The latest reviews with a status (1–100, default 5).</summary>
    IList<ReviewListItem> GetRecentReviews(ReviewStatus status, int count);

    SmartTableResult<ReviewListItem> GetReviewGrid(SmartTableParam param);

    /// <summary>Changes a review's status and republishes the product's rating summary.</summary>
    Task<Result> ChangeReviewStatus(long id, int statusId);

    IList<ReplyListItem> GetRecentReplies(ReplyStatus status, int count);

    SmartTableResult<ReplyListItem> GetReplyGrid(SmartTableParam param);

    Task<Result> ChangeReplyStatus(long id, int statusId);
}

public class ReviewAdminService(IReviewRepository reviewRepository, IReplyRepository replyRepository, IDomainEventPublisher events) : IReviewAdminService
{
    private readonly IReviewRepository _reviewRepository = reviewRepository;
    private readonly IReplyRepository _replyRepository = replyRepository;
    private readonly IDomainEventPublisher _events = events;

    public IList<ReviewListItem> GetRecentReviews(ReviewStatus status, int count) =>
        [.. _reviewRepository.List()
            .Where(x => x.Status == status)
            .OrderByDescending(x => x.CreatedOn)
            .Take(ValidCount(count))
            .Select(x => new ReviewListItem(x.Id, x.ReviewerName, x.EntityName, x.EntitySlug, x.Rating, x.Title, x.Comment, x.Status.ToString(), x.CreatedOn))];

    public SmartTableResult<ReviewListItem> GetReviewGrid(SmartTableParam param)
    {
        var query = _reviewRepository.List();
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
            var status = (ReviewStatus)filter.Status.Value;
            query = query.Where(x => x.Status == status);
        }

        if (filter.Statuses.Count > 0)
        {
            var statuses = filter.Statuses.Select(x => (ReviewStatus)x).ToList();
            query = query.Where(x => statuses.Contains(x.Status));
        }

        if (filter.Ratings.Count > 0)
        {
            query = query.Where(x => filter.Ratings.Contains(x.Rating));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var byAuthor = query.WhereContainsText(x => x.ReviewerName, filter.Search).Select(x => x.Id);
            var byProduct = query.WhereContainsText(x => x.EntityName, filter.Search).Select(x => x.Id);
            query = query.Where(x => byAuthor.Contains(x.Id) || byProduct.Contains(x.Id));
        }

        query = query.WhereInDateRange(x => x.CreatedOn, filter.Created);

        return query.ToSmartTableResult(param,
            x => new ReviewListItem(x.Id, x.ReviewerName, x.EntityName, x.EntitySlug, x.Rating, x.Title, x.Comment, x.Status.ToString(), x.CreatedOn));
    }

    public async Task<Result> ChangeReviewStatus(long id, int statusId)
    {
        var review = await _reviewRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (review == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (!Enum.IsDefined(typeof(ReviewStatus), statusId))
        {
            return Result.Fail("unsupported review status");
        }

        review.Status = (ReviewStatus)statusId;
        await _reviewRepository.SaveChangesAsync();

        var approved = _reviewRepository.Query()
            .Where(x => x.EntityId == review.EntityId && x.EntityTypeId == review.EntityTypeId && x.Status == ReviewStatus.Approved);
        var summary = new ReviewSummaryChanged
        {
            EntityId = review.EntityId,
            EntityTypeId = review.EntityTypeId,
            ReviewsCount = await approved.CountAsync()
        };

        if (summary.ReviewsCount > 0)
        {
            var grouped = await approved.GroupBy(x => x.Rating).Select(x => new { Rating = x.Key, Count = x.Count() }).ToListAsync();
            summary.RatingAverage = grouped.Sum(x => x.Rating * x.Count) / (double)summary.ReviewsCount;
        }

        await _events.Publish(summary);
        await _reviewRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public IList<ReplyListItem> GetRecentReplies(ReplyStatus status, int count) =>
        [.. _replyRepository.List()
            .Where(x => x.Status == status)
            .OrderByDescending(x => x.CreatedOn)
            .Take(ValidCount(count))
            .Select(x => new ReplyListItem(x.Id, x.ReplierName, x.EntityName, x.EntitySlug, x.ReviewTitle, x.Comment, x.Status.ToString(), x.CreatedOn))];

    public SmartTableResult<ReplyListItem> GetReplyGrid(SmartTableParam param)
    {
        var query = _replyRepository.List();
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
            var status = (ReplyStatus)filter.Status.Value;
            query = query.Where(x => x.Status == status);
        }

        if (filter.Statuses.Count > 0)
        {
            var statuses = filter.Statuses.Select(x => (ReplyStatus)x).ToList();
            query = query.Where(x => statuses.Contains(x.Status));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var byAuthor = query.WhereContainsText(x => x.ReplierName, filter.Search).Select(x => x.Id);
            var byProduct = query.WhereContainsText(x => x.EntityName, filter.Search).Select(x => x.Id);
            query = query.Where(x => byAuthor.Contains(x.Id) || byProduct.Contains(x.Id));
        }

        query = query.WhereInDateRange(x => x.CreatedOn, filter.Created);

        return query.ToSmartTableResult(param,
            x => new ReplyListItem(x.Id, x.ReplierName, x.EntityName, x.EntitySlug, x.ReviewTitle, x.Comment, x.Status.ToString(), x.CreatedOn));
    }

    public async Task<Result> ChangeReplyStatus(long id, int statusId)
    {
        var reply = await _replyRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (reply == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (!Enum.IsDefined(typeof(ReplyStatus), statusId))
        {
            return Result.Fail("unsupported reply status");
        }

        reply.Status = (ReplyStatus)statusId;
        await _replyRepository.SaveChangesAsync();
        return Result.Ok();
    }

    private static int ValidCount(int count) => count is <= 0 or > 100 ? 5 : count;
}

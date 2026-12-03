using System;
using System.Linq;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Reviews.Data;
using VibeCommerce.Module.Reviews.Models;

namespace VibeCommerce.Module.Reviews.BackOffice.Controllers
{
    [Area("Reviews")]
    [Authorize(Roles = "admin")]
    [Route("api/reviews")]
    public class ReviewApiController : Controller
    {
        private readonly IReviewRepository _reviewRepository;
        private readonly IDomainEventPublisher _events;

        public ReviewApiController(IReviewRepository reviewRepository, IDomainEventPublisher events)
        {
            _reviewRepository = reviewRepository;
            _events = events;
        }

        [HttpGet]
        public ActionResult Get(int status, int numRecords)
        {
            var reviewStatus = (ReviewStatus) status;
            if ((numRecords <= 0) || (numRecords > 100))
            {
                numRecords = 5;
            }

            var model = _reviewRepository
                .List()
                .Where(x => x.Status == reviewStatus)
                .OrderByDescending(x => x.CreatedOn)
                .Take(numRecords)
                .Select(x => new
                {
                    x.Id,
                    x.ReviewerName,
                    x.EntityName,
                    x.EntitySlug,
                    x.Rating,
                    x.Title,
                    x.Comment,
                    Status = x.Status.ToString(),
                    x.CreatedOn
                });

            return Json(model);
        }

        [HttpPost("grid")]
        public ActionResult List([FromBody] SmartTableParam param)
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

            var reviews = query.ToSmartTableResult(
                param,
                x => new
                {
                    x.Id,
                    x.ReviewerName,
                    x.Rating,
                    x.Title,
                    x.Comment,
                    x.EntityName,
                    x.EntitySlug,
                    Status = x.Status.ToString(),
                    x.CreatedOn
                });

            return Json(reviews);
        }

        [HttpPost("change-status/{id}")]
        public async Task<IActionResult> ChangeStatus(long id, [FromBody] int statusId)
        {
            var review = _reviewRepository.Query().FirstOrDefault(x => x.Id == id);
            if (review == null)
            {
                return NotFound();
            }

            if (Enum.IsDefined(typeof(ReviewStatus), statusId))
            {
                review.Status = (ReviewStatus) statusId;
                _reviewRepository.SaveChanges();

                var rattings = _reviewRepository.Query()
                    .Where(x => x.EntityId == review.EntityId && x.EntityTypeId == review.EntityTypeId && x.Status == ReviewStatus.Approved);

                var reviewSummary = new ReviewSummaryChanged
                {
                    EntityId = review.EntityId,
                    EntityTypeId = review.EntityTypeId,
                    ReviewsCount = rattings.Count()
                };
                if (reviewSummary.ReviewsCount == 0)
                {
                    reviewSummary.RatingAverage = null;
                }
                else
                {
                    var grouped = rattings.GroupBy(x => x.Rating).Select(x => new { Rating = x.Key, Count = x.Count() }).ToList();
                    reviewSummary.RatingAverage = grouped.Select(x => x.Rating * x.Count).Sum() / (double)reviewSummary.ReviewsCount;
                }

                await _events.Publish(reviewSummary);
                await _reviewRepository.SaveChangesAsync();
                return Accepted();
            }
            return BadRequest(new {Error = "unsupported order status"});
        }
    }
}

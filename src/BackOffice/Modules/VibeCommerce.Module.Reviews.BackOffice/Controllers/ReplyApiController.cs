using System;
using System.Linq;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Reviews.Data;
using VibeCommerce.Module.Reviews.Models;

namespace VibeCommerce.Module.Reviews.BackOffice.Controllers
{
    [Area("Reviews")]
    [Authorize(Roles = "admin")]
    [Route("api/review-replies")]
    public class ReplyApiController : Controller
    {
        private readonly IReplyRepository _replyRepository;
        private readonly IDomainEventPublisher _events;

        public ReplyApiController(IReplyRepository replyRepository, IDomainEventPublisher events)
        {
            _replyRepository = replyRepository;
            _events = events;
        }

        [HttpGet]
        public ActionResult Get(int status, int numRecords)
        {
            var replyStatus = (ReplyStatus)status;

            if ((numRecords <= 0) || (numRecords > 100))
            {
                numRecords = 5;
            }

            var model = _replyRepository
                .List()
                .Where(x => x.Status == replyStatus)
                .OrderByDescending(x => x.CreatedOn)
                .Take(numRecords)
                .Select(x => new
                {
                    x.Id,
                    x.ReplierName,
                    x.EntityName,
                    x.EntitySlug,
                    x.ReviewTitle,
                    x.Comment,
                    Status = x.Status.ToString(),
                    x.CreatedOn
                });

            return Json(model);
        }

        [HttpPost("grid")]
        public ActionResult List([FromBody] SmartTableParam param)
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

            var replies = query.ToSmartTableResult(
                param,
                x => new
                {
                    x.Id,
                    x.ReplierName,
                    x.EntityName,
                    x.EntitySlug,
                    x.ReviewTitle,
                    x.Comment,
                    Status = x.Status.ToString(),
                    x.CreatedOn
                });

            return Json(replies);
        }

        [HttpPost("change-status/{id}")]
        public async Task<IActionResult> ChangeStatus(long id, [FromBody] int statusId)
        {
            var reply = _replyRepository.Query().FirstOrDefault(x => x.Id == id);

            if (reply == null)
            {
                return NotFound();
            }

            if (Enum.IsDefined(typeof(ReplyStatus), statusId))
            {
                reply.Status = (ReplyStatus)statusId;
                await _replyRepository.SaveChangesAsync();

                return Accepted();
            }

            return BadRequest(new { Error = "unsupported reply status" });
        }
    }
}

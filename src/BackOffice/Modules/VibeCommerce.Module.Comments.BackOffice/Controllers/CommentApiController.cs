using System;
using System.Linq;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Comments.Data;
using VibeCommerce.Module.Comments.Models;

namespace VibeCommerce.Module.Comments.BackOffice.Controllers
{
    [Area("Comments")]
    [Authorize(Roles = "admin")]
    [Route("api/comments")]
    public class CommentApiController : Controller
    {
        private readonly ICommentRepository _commentRepository;
        private readonly IDomainEventPublisher _events;

        public CommentApiController(ICommentRepository commentRepository, IDomainEventPublisher events)
        {
            _commentRepository = commentRepository;
            _events = events;
        }

        [HttpGet]
        public ActionResult Get(int status, int numRecords)
        {
            var reviewStatus = (CommentStatus) status;
            if ((numRecords <= 0) || (numRecords > 100))
            {
                numRecords = 5;
            }

            var model = _commentRepository
                .List()
                .Where(x => x.Status == reviewStatus)
                .OrderByDescending(x => x.CreatedOn)
                .Take(numRecords)
                .Select(x => new
                {
                    x.Id,
                    x.CommenterName,
                    x.EntityName,
                    x.EntitySlug,
                    x.CommentText,
                    x.ParentId,
                    Status = x.Status.ToString(),
                    x.CreatedOn
                });

            return Json(model);
        }

        [HttpPost("grid")]
        public ActionResult List([FromBody] SmartTableParam param)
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

            var comments = query.ToSmartTableResult(
                param,
                x => new
                {
                    x.Id,
                    x.CommenterName,
                    x.CommentText,
                    x.EntityName,
                    x.EntitySlug,
                    x.ParentId,
                    Type = x.ParentId == null ? "Comment" : "Reply",
                    Status = x.Status.ToString(),
                    x.CreatedOn
                });

            return Json(comments);
        }

        [HttpPost("change-status/{id}")]
        public async Task<IActionResult> ChangeStatus(long id, [FromBody] int statusId)
        {
            var comment = _commentRepository.Query().FirstOrDefault(x => x.Id == id);
            if (comment == null)
            {
                return NotFound();
            }

            if (Enum.IsDefined(typeof(CommentStatus), statusId))
            {
                comment.Status = (CommentStatus) statusId;
                _commentRepository.SaveChanges();

                await _commentRepository.SaveChangesAsync();
                return Accepted();
            }

            return BadRequest(new {Error = "unsupported order status"});
        }
    }
}

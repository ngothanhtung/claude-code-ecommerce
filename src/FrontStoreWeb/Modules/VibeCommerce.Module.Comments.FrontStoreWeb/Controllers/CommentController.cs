using VibeCommerce.Infrastructure.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Module.Comments.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Comments.Data;
using VibeCommerce.Module.Comments.Models;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreWeb.Extensions;

namespace VibeCommerce.Module.Comments.FrontStoreWeb.Controllers
{
    [Area("Comments")]
    [ApiExplorerSettings(IgnoreApi = true)]
    [Route("comments")]
    public class CommentController : Controller
    {
        private const int DefaultPageSize = 10;

        private readonly ICommentRepository _commentRepository;
        private readonly IWorkContext _workContext;
        private readonly IConfiguration _config;

        public CommentController(ICommentRepository commentRepository, IWorkContext workContext, IConfiguration config)
        {
            _commentRepository = commentRepository;
            _workContext = workContext;
            _config = config;
        }

        public async Task<IActionResult> Get(long entityId, string entityTypeId, string search, int page)
        {
            var currentUser = await _workContext.GetCurrentUser();
            var itemsPerPage = DefaultPageSize;
            var offset = (itemsPerPage * page) - itemsPerPage;
            var query = _commentRepository.Query().Where(x => x.EntityId == entityId && x.EntityTypeId == entityTypeId && x.Parent == null);
            if(!User.IsInRole("admin"))
            {
                query = query.Where(x => x.UserId == currentUser.Id || x.Status == CommentStatus.Approved);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.WhereContainsText(x => x.CommenterName, search);
            }
            var totalItems = await query.CountAsync();
            var items = await query.OrderByDescending(x => x.CreatedOn).Select(x => new CommentItem
            {
                Id = x.Id,
                CommentText = x.CommentText,
                CommenterName = x.CommenterName,
                CreatedOn = x.CreatedOn,
                Status = x.Status.ToString(),
                Replies = x.Replies
                            .Where(r => r.Status == CommentStatus.Approved)
                            .OrderByDescending(r => r.CreatedOn)
                            .Select(r => new CommentItem()
                            {
                                Id = r.Id,
                                CommentText = r.CommentText,
                                CommenterName = r.CommenterName,
                                CreatedOn = r.CreatedOn,
                                Status = x.Status.ToString()
                            })
            })
                .Skip(offset)
                .Take(itemsPerPage)
                .ToListAsync();

            return Ok(new { TotalItems = totalItems, Items = items });
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Post([FromBody]CommentForm model)
        {
            if (ModelState.IsValid)
            {
                var user = await _workContext.GetCurrentUser();
                var comment = new Comment
                {
                    ParentId = model.ParentId,
                    CommentText = model.CommentText,
                    CommenterName = user.FullName,
                    Status = CommentStatus.Approved,
                    EntityId = model.EntityId,
                    EntityTypeId = model.EntityTypeId,
                    UserId = user.Id
                };

                if (!User.IsInRole("admin"))
                {
                    var isCommentsRequireApproval = _config.GetValue<bool>("Catalog.IsCommentsRequireApproval");
                    comment.Status = isCommentsRequireApproval ? CommentStatus.Pending : CommentStatus.Approved;
                }

                _commentRepository.Add(comment);
                await _commentRepository.SaveChangesAsync();
                var commentItem = new CommentItem
                {
                    Id = comment.Id,
                    CommentText = comment.CommentText,
                    CommenterName = comment.CommenterName,
                    CreatedOn = comment.CreatedOn,
                    Status = comment.Status.ToString()
                };

                return Ok(commentItem);
            }

            return BadRequest(ModelState);
        }

    }
}

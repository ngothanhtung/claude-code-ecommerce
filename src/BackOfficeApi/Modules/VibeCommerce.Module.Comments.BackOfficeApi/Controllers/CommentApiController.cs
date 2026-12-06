using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Comments.BackOffice.Services;
using VibeCommerce.Module.Comments.Models;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Comments.BackOfficeApi.Controllers;

[Area("Comments")]
[RequirePermission(Permissions.ReviewsView)]
[Route("api/comments")]
public class CommentApiController(ICommentAdminService commentService) : Controller
{
    private readonly ICommentAdminService _commentService = commentService;

    [HttpGet]
    public IActionResult Get(int status, int numRecords) => Json(_commentService.GetRecent((CommentStatus)status, numRecords));

    [HttpPost("grid")]
    public IActionResult List([FromBody] SmartTableParam param) => Json(_commentService.GetGrid(param));

    [RequirePermission(Permissions.ReviewsManage)]
    [HttpPost("change-status/{id}")]
    public async Task<IActionResult> ChangeStatus(long id, [FromBody] int statusId) =>
        this.ToActionResult(await _commentService.ChangeStatus(id, statusId), Accepted);
}

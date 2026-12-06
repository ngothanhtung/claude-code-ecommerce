using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Reviews.BackOffice.Services;
using VibeCommerce.Module.Reviews.Models;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Reviews.BackOfficeApi.Controllers;

[Area("Reviews")]
[RequirePermission(Permissions.ReviewsView)]
[Route("api/review-replies")]
public class ReplyApiController(IReviewAdminService reviewService) : Controller
{
    private readonly IReviewAdminService _reviewService = reviewService;

    [HttpGet]
    public IActionResult Get(int status, int numRecords) => Json(_reviewService.GetRecentReplies((ReplyStatus)status, numRecords));

    [HttpPost("grid")]
    public IActionResult List([FromBody] SmartTableParam param) => Json(_reviewService.GetReplyGrid(param));

    [RequirePermission(Permissions.ReviewsManage)]
    [HttpPost("change-status/{id}")]
    public async Task<IActionResult> ChangeStatus(long id, [FromBody] int statusId) =>
        this.ToActionResult(await _reviewService.ChangeReplyStatus(id, statusId), Accepted);
}

using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Pricing.BackOffice.Services;
using VibeCommerce.Module.Pricing.BackOffice.ViewModels;
using VibeCommerce.Module.Pricing.Services;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Pricing.BackOfficeApi.Controllers;

/// <summary>Reward points: program settings and customers' points (admins only).</summary>
[Area("Pricing")]
[RequirePermission(Permissions.CustomersView)]
[Route("api/reward-points")]
public class RewardPointsApiController(IRewardPointsAdminService rewardPointsService) : Controller
{
    private readonly IRewardPointsAdminService _rewardPointsService = rewardPointsService;

    [HttpGet("settings")]
    public IActionResult GetSettings() => Json(_rewardPointsService.GetSettings());

    [RequirePermission(Permissions.RewardPointsManage)]
    [HttpPut("settings")]
    public async Task<IActionResult> SaveSettings([FromBody] RewardPointsSettings model) =>
        this.ToActionResult(await _rewardPointsService.SaveSettings(model), NoContent);

    /// <summary>A customer's balance and ledger page (<c>?page=1&amp;pageSize=10</c>).</summary>
    [HttpGet("customers/{customerId:long}")]
    public async Task<IActionResult> GetCustomer(long customerId, int page = 1, int pageSize = 10) =>
        await _rewardPointsService.GetCustomer(customerId, page, pageSize) is { } points ? Json(points) : NotFound();

    /// <summary>Adds (positive) or takes off (negative) points.</summary>
    [RequirePermission(Permissions.RewardPointsManage)]
    [HttpPost("customers/{customerId:long}/adjust")]
    public async Task<IActionResult> Adjust(long customerId, [FromBody] RewardPointsAdjustForm model) =>
        this.ToActionResult(await _rewardPointsService.Adjust(customerId, model), NoContent);
}

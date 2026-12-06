using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Orders.BackOffice.Services;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Orders.BackOfficeApi.Controllers;

/// <summary>Sales &gt; Affiliates &gt; Tiers.</summary>
[Area("Orders")]
[RequirePermission(Permissions.AffiliatesView)]
[Route("api/affiliate-tiers")]
public class AffiliateTierApiController(IAffiliateRatesAdminService service) : Controller
{
    private readonly IAffiliateRatesAdminService _service = service;

    /// <summary>Tiers by minimum sales, with their affiliate count.</summary>
    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _service.GetTiers());

    [RequirePermission(Permissions.AffiliatesManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] AffiliateTierForm model) =>
        this.ToActionResult(await _service.CreateTier(model), id => StatusCode(201, new { id }));

    [RequirePermission(Permissions.AffiliatesManage)]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Put(long id, [FromBody] AffiliateTierForm model) => this.ToActionResult(await _service.UpdateTier(id, model), Accepted);

    [RequirePermission(Permissions.AffiliatesManage)]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _service.DeleteTier(id), NoContent);
}

/// <summary>Sales &gt; Affiliates &gt; Commission rules (category / brand / product percents).</summary>
[Area("Orders")]
[RequirePermission(Permissions.AffiliatesView)]
[Route("api/affiliate-commission-rules")]
public class AffiliateCommissionRuleApiController(IAffiliateRatesAdminService service) : Controller
{
    private readonly IAffiliateRatesAdminService _service = service;

    /// <summary>Rules with their target's name (targetType: 1 category, 2 brand, 3 product).</summary>
    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _service.GetRules());

    /// <summary>Adds or updates the rule of each target { targetType, targetIds, rate }.</summary>
    [RequirePermission(Permissions.AffiliatesManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] AffiliateRulesForm model) => this.ToActionResult(await _service.SaveRules(model), NoContent);

    [RequirePermission(Permissions.AffiliatesManage)]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Put(long id, [FromBody] AffiliateRuleRateForm model) => this.ToActionResult(await _service.UpdateRule(id, model?.Rate ?? 0), NoContent);

    [RequirePermission(Permissions.AffiliatesManage)]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _service.DeleteRule(id), NoContent);
}

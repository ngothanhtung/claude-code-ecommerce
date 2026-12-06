using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Orders.BackOffice.Services;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Orders.BackOfficeApi.Controllers;

/// <summary>Promotions &gt; Affiliates &gt; Commissions.</summary>
[Area("Orders")]
[RequirePermission(Permissions.AffiliatesView)]
[Route("api/affiliate-commissions")]
public class AffiliateCommissionApiController(IAffiliateCommissionAdminService service, IAffiliateCommissionService commissions) : Controller
{
    private readonly IAffiliateCommissionAdminService _service = service;
    private readonly IAffiliateCommissionService _commissions = commissions;

    [HttpPost("grid")]
    public async Task<IActionResult> Grid([FromBody] SmartTableParam param) => Json(await _service.GetCommissions(param));

    /// <summary>The commission, its order lines (percent and where it came from) and the other rows of the order.</summary>
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id) => this.ToActionResult(await _service.GetCommission(id), model => Json(model));

    /// <summary>Approves a pending commission now (skips the hold period).</summary>
    [RequirePermission(Permissions.AffiliatesManage)]
    [HttpPost("{id:long}/approve")]
    public async Task<IActionResult> Approve(long id) => this.ToActionResult(await _commissions.Approve(id), NoContent);

    /// <summary>Cancels a commission that is not paid { note }.</summary>
    [RequirePermission(Permissions.AffiliatesManage)]
    [HttpPost("{id:long}/reject")]
    public async Task<IActionResult> Reject(long id, [FromBody] AffiliateNoteForm model) => this.ToActionResult(await _commissions.Reject(id, model?.Note), NoContent);

    /// <summary>Lets a commission the store rejected follow its order again.</summary>
    [RequirePermission(Permissions.AffiliatesManage)]
    [HttpPost("{id:long}/restore")]
    public async Task<IActionResult> Restore(long id) => this.ToActionResult(await _commissions.Restore(id), NoContent);

    /// <summary>Sets the amount { amount, note } of a commission that is not paid.</summary>
    [RequirePermission(Permissions.AffiliatesManage)]
    [HttpPost("{id:long}/adjust")]
    public async Task<IActionResult> Adjust(long id, [FromBody] AffiliateCommissionAdjustForm model) =>
        this.ToActionResult(await _commissions.Adjust(id, model?.Amount ?? 0, model?.Note), NoContent);
}

/// <summary>Promotions &gt; Affiliates &gt; Payouts.</summary>
[Area("Orders")]
[RequirePermission(Permissions.AffiliatesView)]
[Route("api/affiliate-payouts")]
public class AffiliatePayoutApiController(IAffiliateCommissionAdminService service, IAffiliateCommissionService commissions) : Controller
{
    private readonly IAffiliateCommissionAdminService _service = service;
    private readonly IAffiliateCommissionService _commissions = commissions;

    [HttpPost("grid")]
    public async Task<IActionResult> Grid([FromBody] SmartTableParam param) => Json(await _service.GetPayouts(param));

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id) => this.ToActionResult(await _service.GetPayout(id), model => Json(model));

    /// <summary>Pays out every available commission of an affiliate { affiliateId } (no minimum).</summary>
    [RequirePermission(Permissions.AffiliatesPayouts)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] AffiliatePayoutCreateForm model) =>
        this.ToActionResult(Words(await _commissions.CreatePayout(model?.AffiliateId ?? 0, byStore: true)), id => CreatedAtAction(nameof(Get), new { id }, new { id }));

    [RequirePermission(Permissions.AffiliatesPayouts)]
    [HttpPost("{id:long}/processing")]
    public async Task<IActionResult> Processing(long id) => this.ToActionResult(await _commissions.MarkPayoutProcessing(id), NoContent);

    /// <summary>Records the transfer { transactionReference, note }; the commissions become paid.</summary>
    [RequirePermission(Permissions.AffiliatesPayouts)]
    [HttpPost("{id:long}/paid")]
    public async Task<IActionResult> Paid(long id, [FromBody] AffiliatePayoutPaidForm model) =>
        this.ToActionResult(await _commissions.MarkPayoutPaid(id, model?.TransactionReference, model?.Note), NoContent);

    /// <summary>Refuses an open payout { note }; its commissions are available again.</summary>
    [RequirePermission(Permissions.AffiliatesPayouts)]
    [HttpPost("{id:long}/reject")]
    public async Task<IActionResult> Reject(long id, [FromBody] AffiliateNoteForm model) => this.ToActionResult(await _commissions.RejectPayout(id, model?.Note), NoContent);

    private Result<long> Words(Result<long> result) =>
        result.Success || result.Error == ResultErrors.NotFound ? result : Result.Fail<long>(_service.Describe(result.Error));
}

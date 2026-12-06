using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Orders.BackOffice.Services;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;
using VibeCommerce.Module.Pricing.Services;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Orders.BackOfficeApi.Controllers;

/// <summary>Sales &gt; Gift cards.</summary>
[Area("Orders")]
[RequirePermission(Permissions.GiftCardsView)]
[Route("api/gift-cards")]
public class GiftCardApiController(IGiftCardAdminService service) : Controller
{
    private readonly IGiftCardAdminService _service = service;

    [HttpPost("grid")]
    public async Task<IActionResult> Grid([FromBody] SmartTableParam param) => Json(await _service.GetGrid(param));

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id) => this.ToActionResult(await _service.Get(id), model => Json(model));

    [RequirePermission(Permissions.GiftCardsManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] GiftCardForm model) =>
        this.ToActionResult(await _service.Create(model), id => CreatedAtAction(nameof(Get), new { id }, new { id }));

    [RequirePermission(Permissions.GiftCardsManage)]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Put(long id, [FromBody] GiftCardForm model) => this.ToActionResult(await _service.Update(id, model), Accepted);

    [RequirePermission(Permissions.GiftCardsManage)]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _service.Delete(id), NoContent);

    /// <summary>A new unique code for the form.</summary>
    [RequirePermission(Permissions.GiftCardsManage)]
    [HttpPost("generate-code")]
    public async Task<IActionResult> GenerateCode() => Json(new { code = await _service.GenerateCode() });

    /// <summary>Emails the recipient the code.</summary>
    [RequirePermission(Permissions.GiftCardsManage)]
    [HttpPost("{id:long}/notify")]
    public async Task<IActionResult> Notify(long id) => this.ToActionResult(await _service.Notify(id), Accepted);

    [HttpGet("settings")]
    public IActionResult GetSettings() => Json(_service.GetSettings());

    [RequirePermission(Permissions.GiftCardsManage)]
    [HttpPut("settings")]
    public async Task<IActionResult> PutSettings([FromBody] GiftCardSettings settings) => this.ToActionResult(await _service.SaveSettings(settings), Accepted);
}

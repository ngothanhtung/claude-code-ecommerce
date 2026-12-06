using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Helpers;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Catalog.BackOffice.Services;
using VibeCommerce.Module.Catalog.BackOffice.ViewModels;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Catalog.BackOfficeApi.Controllers;

[Area("Catalog")]
[Authorize]
[Route("api/product-widgets")]
public class ProductWidgetApiController(IWidgetFormService<ProductWidgetForm> widgetService) : Controller
{
    private readonly IWidgetFormService<ProductWidgetForm> _widgetService = widgetService;

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _widgetService.Get(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.WidgetsManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] ProductWidgetForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _widgetService.Create(model), id => CreatedAtAction(nameof(Get), new { id }, null));
    }

    [RequirePermission(Permissions.WidgetsManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] ProductWidgetForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _widgetService.Update(id, model), Accepted);
    }

    [HttpGet("available-orderby")]
    public IActionResult GetAvailableOrderBy() =>
        Json(EnumHelper.ToDictionary(typeof(ProductWidgetOrderBy)).Select(x => new { Id = x.Key.ToString(), Name = x.Value }));
}

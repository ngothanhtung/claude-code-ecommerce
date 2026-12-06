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
[Route("api/product-prices")]
public class ProductPriceApiController(IProductPriceAdminService priceService) : Controller
{
    private readonly IProductPriceAdminService _priceService = priceService;

    [HttpPost("grid")]
    public async Task<IActionResult> List([FromBody] SmartTableParam param) => Ok(await _priceService.GetGrid(param));

    [RequirePermission(Permissions.ProductsManage)]
    [HttpPut]
    public async Task<IActionResult> Put([FromBody] IList<ProductPriceItemForm> productPriceItemForms)
    {
        await _priceService.Update(productPriceItemForms);
        return Accepted();
    }
}

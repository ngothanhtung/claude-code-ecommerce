using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Catalog.BackOffice.Services;
using VibeCommerce.Module.Catalog.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Catalog.BackOfficeApi.Controllers;

/// <summary>Products of the back office (see <see cref="IProductAdminService"/>); forms are multipart (images, documents).</summary>
[Area("Catalog")]
[Authorize]
[Route("api/products")]
public class ProductApiController(IProductAdminService productService) : Controller
{
    private readonly IProductAdminService _productService = productService;

    [HttpGet("quick-search")]
    public async Task<IActionResult> QuickSearch(string name) => Ok(await _productService.QuickSearch(name));

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => this.ToActionResult(await _productService.Get(id), product => Json(product));

    [HttpPost("grid")]
    public async Task<IActionResult> List([FromBody] SmartTableParam param) => Json(await _productService.GetGrid(param));

    [RequirePermission(Permissions.ProductsManage)]
    [HttpPost]
    public async Task<IActionResult> Post(ProductForm model)
    {
        BindUploadedFiles(model);
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _productService.Create(model), id => CreatedAtAction(nameof(Get), new { id }, new { id }));
    }

    [RequirePermission(Permissions.ProductsManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, ProductForm model)
    {
        BindUploadedFiles(model);
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _productService.Update(id, model), Accepted);
    }

    [RequirePermission(Permissions.ProductsManage)]
    [HttpPost("change-status/{id}")]
    public async Task<IActionResult> ChangeStatus(long id) => this.ToActionResult(await _productService.TogglePublished(id), Accepted);

    [RequirePermission(Permissions.ProductsManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _productService.Delete(id), NoContent);

    /// <summary>The model binder cannot map the file collections (productImages[0], product[variations][1][newImages]…).</summary>
    private void BindUploadedFiles(ProductForm model)
    {
        foreach (var file in Request.Form.Files)
        {
            if (file.Name.Contains("productImages"))
            {
                model.ProductImages.Add(file);
            }
            else if (file.Name.Contains("productDocuments"))
            {
                model.ProductDocuments.Add(file);
            }
            else if (file.Name.Contains("product[variations]"))
            {
                var key = file.Name.Replace("product", "");
                var keyParts = key.Split(['[', ']'], StringSplitOptions.RemoveEmptyEntries);
                var variantIndex = int.Parse(keyParts[1]);
                if (key.Contains("newImages"))
                {
                    model.Product.Variations[variantIndex].NewImages.Add(file);
                }
                else
                {
                    model.Product.Variations[variantIndex].ThumbnailImage = file;
                }
            }
        }
    }
}

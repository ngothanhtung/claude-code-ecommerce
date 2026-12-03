using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Cms.BackOffice.ViewModels;
using VibeCommerce.Module.Cms.ViewModels;
using VibeCommerce.Module.Core.BackOffice.Services;

namespace VibeCommerce.Module.Cms.BackOfficeApi.Controllers;

/// <summary>Space bar widgets, posted as multipart forms (items[i][title|description|iconHtml|image|uploadImage]).</summary>
[Area("Cms")]
[Authorize(Roles = "admin")]
[Route("api/spacebar-widgets")]
public class SpaceBarWidgetApiContorller(IWidgetFormService<SpaceBarWidgetForm> widgetService) : Controller
{
    private readonly IWidgetFormService<SpaceBarWidgetForm> _widgetService = widgetService;

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _widgetService.Get(id) is { } model ? Json(model) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Post(IFormCollection formCollection) =>
        this.ToActionResult(await _widgetService.Create(ToForm(formCollection)), id => CreatedAtAction(nameof(Get), new { id }, null));

    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, IFormCollection formCollection) =>
        this.ToActionResult(await _widgetService.Update(id, ToForm(formCollection)), Accepted);

    private static SpaceBarWidgetForm ToForm(IFormCollection form)
    {
        var model = new SpaceBarWidgetForm
        {
            Name = form["name"],
            WidgetZoneId = long.TryParse(form["widgetZoneId"], out var zoneId) ? zoneId : 0,
            DisplayOrder = int.TryParse(form["displayOrder"], out var displayOrder) ? displayOrder : 0,
            PublishStart = DateTimeOffset.TryParse(form["publishStart"], out var publishStart) ? publishStart : null,
            PublishEnd = DateTimeOffset.TryParse(form["publishEnd"], out var publishEnd) ? publishEnd : null
        };

        var numberOfItems = int.TryParse(form["numberOfItems"], out var count) ? count : 0;
        for (var i = 0; i < numberOfItems; i++)
        {
            model.Items.Add(new SpaceBarWidgetSetting
            {
                Title = form[$"items[{i}][title]"],
                Description = form[$"items[{i}][description]"],
                IconHtml = form[$"items[{i}][iconHtml]"],
                Image = form[$"items[{i}][image]"],
                UploadImage = form.Files[$"items[{i}][uploadImage]"]
            });
        }

        return model;
    }
}

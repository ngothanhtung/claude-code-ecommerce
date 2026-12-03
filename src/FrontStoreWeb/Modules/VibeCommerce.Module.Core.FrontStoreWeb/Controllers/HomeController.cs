using System;
using System.Linq;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using VibeCommerce.Module.Core.FrontStore.Services;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Core.FrontStoreWeb.Controllers;

[Area("Core")]
[ApiExplorerSettings(IgnoreApi = true)]
public class HomeController(ILoggerFactory factory, IStoreWidgetService storeWidgetService) : Controller
{
    private readonly ILogger _logger = factory.CreateLogger("Unhandled Error");
    private readonly IStoreWidgetService _storeWidgetService = storeWidgetService;

    public IActionResult TestError()
    {
        throw new Exception("Test behavior in case of error");
    }

    [HttpGet("/")]
    public IActionResult Index()
    {
        var model = new HomeViewModel
        {
            WidgetInstances = [.. _storeWidgetService.GetPublishedWidgets().Select(x => new WidgetInstanceViewModel
            {
                Id = x.Id,
                Name = x.Name,
                ViewComponentName = x.ViewComponentName,
                WidgetId = x.WidgetId,
                WidgetZoneId = x.WidgetZoneId,
                Data = x.Data,
                HtmlData = x.HtmlData
            })]
        };

        return View(model);
    }

    [HttpGet("/Home/ErrorWithCode/{statusCode}")]
    public IActionResult ErrorWithCode(int statusCode)
    {
        if (statusCode == 404)
        {
            return View("404");
        }

        return View("Error");
    }

    [HttpGet("/Home/Error")]
    public IActionResult Error()
    {
        var feature = HttpContext.Features.Get<IExceptionHandlerFeature>();
        var error = feature?.Error;

        if (error != null)
        {
            _logger.LogError(error.Message, error);
        }

        return View("Error");
    }
}

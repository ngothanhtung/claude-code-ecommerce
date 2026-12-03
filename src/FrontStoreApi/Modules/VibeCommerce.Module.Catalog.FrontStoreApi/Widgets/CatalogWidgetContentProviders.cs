using System;
using System.Collections.Generic;
using System.Linq;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Module.Catalog.FrontStore.Services;
using VibeCommerce.Module.Catalog.FrontStoreApi.Controllers;
using VibeCommerce.Module.Catalog.FrontStoreApi.ViewModels;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.FrontStore.Services;
using VibeCommerce.Module.Core.FrontStoreApi.Widgets;

namespace VibeCommerce.Module.Catalog.FrontStoreApi.Widgets;

public class ProductListWidgetContent
{
    public IList<ProductSummaryDto> Products { get; set; } = [];
}

public class CategoryWidgetContent
{
    public WidgetCategoryDto Category { get; set; }
}

public class WidgetCategoryDto
{
    public long Id { get; set; }

    public string Name { get; set; }

    public string Slug { get; set; }

    public string Description { get; set; }

    public string ThumbnailUrl { get; set; }
}

/// <summary>ProductWidget: products of a category / featured, newest, best selling or on sale.</summary>
public class ProductWidgetContentProvider(IStoreWidgetCatalogService widgetCatalogService) : IStoreWidgetContentProvider
{
    private readonly IStoreWidgetCatalogService _widgetCatalogService = widgetCatalogService;

    public string WidgetId => "ProductWidget";

    public object GetContent(StoreWidget widget, Func<string, string> absoluteUrl)
    {
        var setting = VibeJson.Deserialize<ProductWidgetSetting>(widget.Data) ?? new ProductWidgetSetting();
        var products = _widgetCatalogService.GetWidgetProducts(setting);
        return products.Count == 0 ? null : new ProductListWidgetContent { Products = [.. products.Select(p => CatalogApiMapper.Summary(p, absoluteUrl))] };
    }
}

/// <summary>SimpleProductWidget: products picked by hand.</summary>
public class SimpleProductWidgetContentProvider(IStoreWidgetCatalogService widgetCatalogService) : IStoreWidgetContentProvider
{
    private readonly IStoreWidgetCatalogService _widgetCatalogService = widgetCatalogService;

    public string WidgetId => "SimpleProductWidget";

    public object GetContent(StoreWidget widget, Func<string, string> absoluteUrl)
    {
        var setting = VibeJson.Deserialize<SimpleProductWidgetSetting>(widget.Data) ?? new SimpleProductWidgetSetting();
        var products = _widgetCatalogService.GetProducts(setting.Products.Select(x => x.Id));
        return products.Count == 0 ? null : new ProductListWidgetContent { Products = [.. products.Select(p => CatalogApiMapper.Summary(p, absoluteUrl))] };
    }
}

/// <summary>CategoryWidget: one category banner.</summary>
public class CategoryWidgetContentProvider(IStoreWidgetCatalogService widgetCatalogService) : IStoreWidgetContentProvider
{
    private readonly IStoreWidgetCatalogService _widgetCatalogService = widgetCatalogService;

    public string WidgetId => "CategoryWidget";

    public object GetContent(StoreWidget widget, Func<string, string> absoluteUrl)
    {
        var setting = VibeJson.Deserialize<CategoryWidgetSettings>(widget.Data);
        var category = setting == null ? null : _widgetCatalogService.GetCategory(setting.CategoryId);
        return category == null ? null : new CategoryWidgetContent
        {
            Category = new WidgetCategoryDto
            {
                Id = category.Id,
                Name = category.Name,
                Slug = category.Slug,
                Description = category.Description,
                ThumbnailUrl = absoluteUrl(category.ThumbnailUrl)
            }
        };
    }
}

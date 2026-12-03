using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Module.Catalog.BackOffice.ViewModels;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Catalog.BackOffice.Services;

/// <summary>Category widget: the categories to show, as JSON.</summary>
public class CategoryWidgetFormService(IRepository<WidgetInstance> widgetInstanceRepository) : WidgetFormService<CategoryWidgetForm>(widgetInstanceRepository)
{
    protected override string WidgetId => "CategoryWidget";

    protected override Task ReadData(WidgetInstance widget, CategoryWidgetForm form)
    {
        form.Settings = VibeJson.Deserialize<CategoryWidgetSettings>(widget.Data);
        return Task.CompletedTask;
    }

    protected override Task<Result> WriteData(CategoryWidgetForm form, WidgetInstance widget, bool isNew)
    {
        widget.Data = VibeJson.Serialize(form.Settings);
        return Task.FromResult(Result.Ok());
    }
}

/// <summary>Product widget: a product list by category/ordering, as JSON.</summary>
public class ProductWidgetFormService(IRepository<WidgetInstance> widgetInstanceRepository) : WidgetFormService<ProductWidgetForm>(widgetInstanceRepository)
{
    protected override string WidgetId => "ProductWidget";

    protected override Task ReadData(WidgetInstance widget, ProductWidgetForm form)
    {
        form.Setting = VibeJson.Deserialize<ProductWidgetSetting>(widget.Data);
        return Task.CompletedTask;
    }

    protected override Task<Result> WriteData(ProductWidgetForm form, WidgetInstance widget, bool isNew)
    {
        widget.Data = VibeJson.Serialize(form.Setting);
        return Task.FromResult(Result.Ok());
    }
}

/// <summary>Simple product widget: a hand-picked product list, as JSON.</summary>
public class SimpleProductWidgetFormService(IRepository<WidgetInstance> widgetInstanceRepository) : WidgetFormService<SimpleProductWidgetForm>(widgetInstanceRepository)
{
    protected override string WidgetId => "SimpleProductWidget";

    protected override Task ReadData(WidgetInstance widget, SimpleProductWidgetForm form)
    {
        form.Setting = VibeJson.Deserialize<SimpleProductWidgetSetting>(widget.Data) ?? new SimpleProductWidgetSetting();
        return Task.CompletedTask;
    }

    protected override Task<Result> WriteData(SimpleProductWidgetForm form, WidgetInstance widget, bool isNew)
    {
        widget.Data = VibeJson.Serialize(form.Setting);
        return Task.FromResult(Result.Ok());
    }
}

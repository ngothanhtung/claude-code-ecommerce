using System.Globalization;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.ProductRecentlyViewed.BackOffice.ViewModels;

namespace VibeCommerce.Module.ProductRecentlyViewed.BackOffice.Services;

/// <summary>"Recently viewed products" widget: its data is the number of products shown.</summary>
public class RecentlyViewedWidgetFormService(IRepository<WidgetInstance> widgetInstanceRepository)
    : WidgetFormService<RecentlyViewedWidgetForm>(widgetInstanceRepository)
{
    protected override string WidgetId => "RecentlyViewedWidget";

    protected override Task ReadData(WidgetInstance widget, RecentlyViewedWidgetForm form)
    {
        form.ItemCount = VibeJson.Deserialize<int>(widget.Data);
        return Task.CompletedTask;
    }

    protected override Task<Result> WriteData(RecentlyViewedWidgetForm form, WidgetInstance widget, bool isNew)
    {
        widget.Data = form.ItemCount.ToString(CultureInfo.InvariantCulture);
        return Task.FromResult(Result.Ok());
    }
}

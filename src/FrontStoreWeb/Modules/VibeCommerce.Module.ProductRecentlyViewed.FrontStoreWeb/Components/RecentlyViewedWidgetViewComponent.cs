using VibeCommerce.Infrastructure.Json;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Core.ViewModels;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.ProductRecentlyViewed.FrontStoreWeb.ViewModels;

namespace VibeCommerce.Module.ProductRecentlyViewed.FrontStoreWeb.Components
{
    public class RecentlyViewedWidgetViewComponent: ViewComponent
    {
        private IMediaService _mediaService;

        public RecentlyViewedWidgetViewComponent(IMediaService mediaService)
        {
            _mediaService = mediaService;
        }

        public IViewComponentResult Invoke(WidgetInstanceViewModel widgetInstance)
        {
            var model = new RecentlyViewedWidgetViewComponentVm
            {
                Id = widgetInstance.Id,
                ItemCount = VibeJson.Deserialize<int>(widgetInstance.Data)
            };

            return View(this.GetViewPath(), model);
        }

    }
}

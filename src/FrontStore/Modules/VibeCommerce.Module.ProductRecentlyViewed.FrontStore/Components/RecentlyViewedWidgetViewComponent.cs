using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.FrontStore.ViewModels;
using VibeCommerce.Module.Core.ViewModels;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.ProductRecentlyViewed.FrontStore.ViewModels;

namespace VibeCommerce.Module.ProductRecentlyViewed.FrontStore.Components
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
                ItemCount = JsonConvert.DeserializeObject<int>(widgetInstance.Data)
            };

            return View(this.GetViewPath(), model);
        }

    }
}

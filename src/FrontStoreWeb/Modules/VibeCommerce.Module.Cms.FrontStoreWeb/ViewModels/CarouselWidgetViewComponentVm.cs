using System.Collections.Generic;
using VibeCommerce.Module.Cms.ViewModels;

namespace VibeCommerce.Module.Cms.FrontStoreWeb.ViewModels
{
    public class CarouselWidgetViewComponentVm
    {
        public long Id { get; set; }

        public int DataInterval { get; set; } = 6000;

        public IList<CarouselWidgetViewComponentItemVm> Items { get; set; } = new List<CarouselWidgetViewComponentItemVm>();
    }
}

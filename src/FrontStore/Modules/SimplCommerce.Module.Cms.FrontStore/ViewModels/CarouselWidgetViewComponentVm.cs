using System.Collections.Generic;
using SimplCommerce.Module.Cms.ViewModels;

namespace SimplCommerce.Module.Cms.FrontStore.ViewModels
{
    public class CarouselWidgetViewComponentVm
    {
        public long Id { get; set; }

        public int DataInterval { get; set; } = 6000;

        public IList<CarouselWidgetViewComponentItemVm> Items { get; set; } = new List<CarouselWidgetViewComponentItemVm>();
    }
}

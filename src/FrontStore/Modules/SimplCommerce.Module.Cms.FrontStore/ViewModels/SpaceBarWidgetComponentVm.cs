using System.Collections.Generic;
using SimplCommerce.Module.Cms.ViewModels;

namespace SimplCommerce.Module.Cms.FrontStore.ViewModels
{
    public class SpaceBarWidgetComponentVm
    {
        public long Id { get; set; }

        public string WidgetName { get; set; }

        public List<SpaceBarWidgetSetting> Items { get; set; }
    }
}

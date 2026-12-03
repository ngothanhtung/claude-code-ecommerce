using System.Collections.Generic;
using VibeCommerce.Module.Cms.ViewModels;

namespace VibeCommerce.Module.Cms.FrontStoreWeb.ViewModels
{
    public class SpaceBarWidgetComponentVm
    {
        public long Id { get; set; }

        public string WidgetName { get; set; }

        public List<SpaceBarWidgetSetting> Items { get; set; }
    }
}

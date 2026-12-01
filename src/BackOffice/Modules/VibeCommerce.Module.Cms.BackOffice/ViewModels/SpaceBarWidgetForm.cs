using System.Collections.Generic;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.ViewModels;
using VibeCommerce.Module.Cms.ViewModels;

namespace VibeCommerce.Module.Cms.BackOffice.ViewModels
{
    public class SpaceBarWidgetForm : WidgetFormBase
    {
        public IList<SpaceBarWidgetSetting> Items = new List<SpaceBarWidgetSetting>();
    }
}

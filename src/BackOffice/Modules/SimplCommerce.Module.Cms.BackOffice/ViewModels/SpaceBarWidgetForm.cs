using System.Collections.Generic;
using SimplCommerce.Module.Core.BackOffice.ViewModels;
using SimplCommerce.Module.Core.ViewModels;
using SimplCommerce.Module.Cms.ViewModels;

namespace SimplCommerce.Module.Cms.BackOffice.ViewModels
{
    public class SpaceBarWidgetForm : WidgetFormBase
    {
        public IList<SpaceBarWidgetSetting> Items = new List<SpaceBarWidgetSetting>();
    }
}

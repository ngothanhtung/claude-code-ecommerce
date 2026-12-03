using System.Collections.Generic;
using VibeCommerce.Module.Cms.ViewModels;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Cms.BackOffice.ViewModels;

public class SpaceBarWidgetForm : WidgetFormBase
{
    public IList<SpaceBarWidgetSetting> Items { get; set; } = [];
}

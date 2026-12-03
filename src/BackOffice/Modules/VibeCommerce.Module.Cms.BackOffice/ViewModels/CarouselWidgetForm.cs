using System.Collections.Generic;
using VibeCommerce.Module.Cms.ViewModels;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Cms.BackOffice.ViewModels;

public class CarouselWidgetForm : WidgetFormBase
{
    public IList<CarouselWidgetItemForm> Items { get; set; } = [];
}

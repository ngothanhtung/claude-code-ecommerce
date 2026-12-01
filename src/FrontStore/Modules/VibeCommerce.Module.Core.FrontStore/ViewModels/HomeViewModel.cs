using System.Collections.Generic;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Core.FrontStore.ViewModels
{
    public class HomeViewModel
    {
        public IList<WidgetInstanceViewModel> WidgetInstances { get; set; } = new List<WidgetInstanceViewModel>();
    }
}

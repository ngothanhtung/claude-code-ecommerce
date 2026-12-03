using System.Collections.Generic;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Core.FrontStoreWeb.ViewModels
{
    public class HomeViewModel
    {
        public IList<WidgetInstanceViewModel> WidgetInstances { get; set; } = new List<WidgetInstanceViewModel>();
    }
}

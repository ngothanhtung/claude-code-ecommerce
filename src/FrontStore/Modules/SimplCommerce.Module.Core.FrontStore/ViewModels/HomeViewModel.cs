using System.Collections.Generic;
using SimplCommerce.Module.Core.ViewModels;

namespace SimplCommerce.Module.Core.FrontStore.ViewModels
{
    public class HomeViewModel
    {
        public IList<WidgetInstanceViewModel> WidgetInstances { get; set; } = new List<WidgetInstanceViewModel>();
    }
}

using System;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;

namespace VibeCommerce.Module.PaymentCoD.FrontStoreWeb.Components
{
    public class CoDLandingViewComponent : ViewComponent
    {
        public IViewComponentResult Invoke(Guid checkoutId)
        {
            return View(this.GetViewPath(), checkoutId);
        }
    }
}

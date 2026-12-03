using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Comments.FrontStoreWeb.ViewModels;

namespace VibeCommerce.Module.Comments.FrontStoreWeb.Components
{
    public class CommentViewComponent : ViewComponent
    {
        public IViewComponentResult Invoke(long entityId, string entityTypeId)
        {

            var model = new CommentVm
            {
                EntityId = entityId,
                EntityTypeId = entityTypeId
            };

            return View(this.GetViewPath(), model);
        }
    }
}

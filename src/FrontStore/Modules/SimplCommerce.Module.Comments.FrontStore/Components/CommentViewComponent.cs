using Microsoft.AspNetCore.Mvc;
using SimplCommerce.Infrastructure.Web;
using SimplCommerce.Module.Comments.FrontStore.ViewModels;

namespace SimplCommerce.Module.Comments.FrontStore.Components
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

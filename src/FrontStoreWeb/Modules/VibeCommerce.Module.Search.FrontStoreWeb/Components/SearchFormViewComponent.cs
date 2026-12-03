using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Search.FrontStoreWeb.ViewModels;

namespace VibeCommerce.Module.Search.FrontStoreWeb.Components;

public class SearchFormViewComponent(IRepository<Category> categoryRepository) : ViewComponent
{
    private IRepository<Category> _categoryRepository = categoryRepository;

    public IViewComponentResult Invoke()
    {
        var model = new SearchForm();
        model.AvailableCategories = [.. _categoryRepository
            .Query()
            .Where(x => x.IsPublished && x.Parent == null)
            .Select(x => new SelectListItem
            {
                Value = x.Slug,
                Text = x.Name
            })];

        model.Query = Request.Query["query"];
        model.Category = Request.Query["category"];

        return View(this.GetViewPath(), model);
    }
}

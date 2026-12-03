using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStoreWeb.Components;

public class CategoryBreadcrumbViewComponent(IRepository<Category> categoryRepository, IContentLocalizationService contentLocalizationService) : ViewComponent
{
    private readonly IRepository<Category> _categoryRepository = categoryRepository;
    private readonly IContentLocalizationService _contentLocalizationService = contentLocalizationService;

    public IViewComponentResult Invoke(long? categoryId, IEnumerable<long> categoryIds)
    {
        IList<BreadcrumbViewModel> breadcrumbs;
        if (categoryId.HasValue)
        {
            breadcrumbs = Create(categoryId.Value);
        }
        else
        {
            var breadcrumbList = categoryIds.Select(Create).ToList();
            breadcrumbs = breadcrumbList.OrderByDescending(x => x.Count).First();
        }

        return View(this.GetViewPath(), breadcrumbs);
    }

    private IList<BreadcrumbViewModel> Create(long categoryId)
    {
        var category = _categoryRepository
            .Query()
            .Include(x => x.Parent)
            .FirstOrDefault(x => x.Id == categoryId);
        var breadcrumbModels = new List<BreadcrumbViewModel>
        {
            new() {
                Text = _contentLocalizationService.GetLocalizedProperty(category, nameof(category.Name), category.Name),
                Url = category.Slug
            }
        };
        var parentCategory = category.Parent;
        while (parentCategory != null)
        {
            breadcrumbModels.Insert(0, new BreadcrumbViewModel
            {
                Text = _contentLocalizationService.GetLocalizedProperty(parentCategory, nameof(parentCategory.Name), parentCategory.Name),
                Url = parentCategory.Slug
            });
            parentCategory = parentCategory.Parent;
        }

        return breadcrumbModels;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Cms.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Cms.ViewModels;
using VibeCommerce.Module.Cms.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Cms.FrontStoreWeb.Components
{
    public class MenuViewComponent : ViewComponent
    {
        private readonly IRepository<Menu> _menuRepository;
        private readonly IContentLocalizationService _contentLocalizationService;

        public MenuViewComponent(IRepository<Menu> menuRepository, IContentLocalizationService contentLocalizationService)
        {
            _menuRepository = menuRepository;
            _contentLocalizationService = contentLocalizationService;
        }

        public async Task<IViewComponentResult> InvokeAsync(long menuId)
        {
            var menu = await _menuRepository.Query().Include(x => x.MenuItems).ThenInclude(m => m.Entity).FirstOrDefaultAsync(x => x.Id == menuId);
            if(menu == null)
            {
                throw new ArgumentException($"Cannot found menu item id {menuId}");
            }

            var menuItemVms = new List<MenuItemVm>();
            var menuItems = menu.MenuItems.Where(x => !x.ParentId.HasValue).OrderBy(x => x.DisplayOrder);

            var menuItemEntityTypes = menu.MenuItems.Where(x => x?.Entity?.EntityTypeId != null).Select(x => x.Entity.EntityTypeId).Distinct();
            var menuItemEntityTypeTranslations = menuItemEntityTypes.ToDictionary(k => k, v => _contentLocalizationService.GetLocalizationFunction(entityType: v));

            foreach (var item in menuItems)
            {
                var menuItemVm = Map(item, menuItemEntityTypeTranslations);
                menuItemVms.Add(menuItemVm);
            }

            return View(this.GetViewPath(), menuItemVms);
        }

        /// <summary>Site-relative links ("/about-us") keep the page's language prefix ("/en/about-us").</summary>
        private string LocalLink(string link) =>
            !string.IsNullOrEmpty(link) && link.StartsWith('/') && !link.StartsWith("//", StringComparison.Ordinal) ? Url.Content("~" + link) : link;

        private MenuItemVm Map(MenuItem menuItem, Dictionary<string, Func<long, string, string, string>> menuItemEntityTypeTranslations)
        {
            // Custom links are translated on the menu item itself; linked items use their entity's translation.
            var menuItemName = menuItem.Entity == null
                                ? _contentLocalizationService.GetLocalizedProperty(nameof(MenuItem), menuItem.Id, nameof(menuItem.Name), menuItem.Name)
                                : menuItemEntityTypeTranslations[menuItem.Entity.EntityTypeId](menuItem.Entity.EntityId, nameof(menuItem.Entity.Name), menuItem.Entity.Name);

            var menuItemVm = new MenuItemVm
            {
                Id = menuItem.Id,
                Name = menuItemName,
                Link = LocalLink(menuItem.Entity == null ? menuItem.CustomLink : $"/{menuItem.Entity.Slug}")
            };

            var childItems = menuItem.Children.OrderBy(x => x.DisplayOrder);
            foreach (var childItem in childItems)
            {
                var childMenuItemVm = Map(childItem, menuItemEntityTypeTranslations);
                menuItemVm.AddChildItem(childMenuItemVm);
            }

            return menuItemVm;
        }
    }
}

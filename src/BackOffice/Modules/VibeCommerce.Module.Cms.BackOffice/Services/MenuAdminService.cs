using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Cms.BackOffice.ViewModels;
using VibeCommerce.Module.Cms.Models;

namespace VibeCommerce.Module.Cms.BackOffice.Services;

/// <summary>Navigation menus and their items (links to entities or custom URLs).</summary>
public interface IMenuAdminService
{
    Task<IList<MenuListItem>> GetMenus();

    /// <summary>The menu with its items in display order, or null.</summary>
    Task<MenuForm> Get(long id);

    Task<MenuListItem> Create(MenuForm model);

    /// <summary>Updates the menu and its items; items missing from <paramref name="model"/> are deleted.</summary>
    Task<Result> Update(long id, MenuForm model);

    /// <summary>System menus cannot be deleted.</summary>
    Task<Result> Delete(long id);

    /// <summary>Adds items to the menu and returns them with their ids.</summary>
    Task<Result<IList<MenuItemForm>>> AddItems(long menuId, IList<MenuItemForm> items);

    Task<Result> DeleteItem(long itemId);
}

public class MenuAdminService(IRepository<Menu> menuRepository, IRepository<MenuItem> menuItemRepository) : IMenuAdminService
{
    private readonly IRepository<Menu> _menuRepository = menuRepository;
    private readonly IRepository<MenuItem> _menuItemRepository = menuItemRepository;

    public async Task<IList<MenuListItem>> GetMenus() =>
        await _menuRepository.Query().Select(x => new MenuListItem(x.Id, x.Name, x.IsPublished, x.IsSystem)).ToListAsync();

    public async Task<MenuForm> Get(long id)
    {
        var menu = await _menuRepository.Query()
            .Include(x => x.MenuItems).ThenInclude(m => m.Entity)
            .FirstOrDefaultAsync(x => x.Id == id);
        return menu == null ? null : new MenuForm
        {
            Id = menu.Id,
            Name = menu.Name,
            IsPublished = menu.IsPublished,
            Items = [.. menu.MenuItems.Select(x => new MenuItemForm
            {
                Id = x.Id,
                EntityId = x.EntityId,
                ParentId = x.ParentId,
                Name = x.Entity == null ? x.Name : x.Entity.Name,
                CustomLink = x.CustomLink,
                DisplayOrder = x.DisplayOrder,
            }).OrderBy(x => x.DisplayOrder)]
        };
    }

    public async Task<MenuListItem> Create(MenuForm model)
    {
        var menu = new Menu { Name = model.Name, IsPublished = model.IsPublished };
        _menuRepository.Add(menu);
        await _menuRepository.SaveChangesAsync();
        return new MenuListItem(menu.Id, menu.Name, menu.IsPublished, menu.IsSystem);
    }

    public async Task<Result> Update(long id, MenuForm model)
    {
        var menu = await _menuRepository.Query().Include(x => x.MenuItems).FirstOrDefaultAsync(x => x.Id == id);
        if (menu == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        menu.Name = model.Name;
        menu.IsPublished = model.IsPublished;
        foreach (var item in menu.MenuItems.ToList())
        {
            var modelItem = model.Items.FirstOrDefault(x => x.Id == item.Id);
            if (modelItem == null)
            {
                _menuItemRepository.Remove(item);
                continue;
            }

            item.EntityId = modelItem.EntityId;
            item.Name = modelItem.Name;
            item.CustomLink = modelItem.CustomLink;
            item.ParentId = modelItem.ParentId;
            item.DisplayOrder = modelItem.DisplayOrder;
        }

        await _menuRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> Delete(long id)
    {
        var menu = await _menuRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (menu == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (menu.IsSystem)
        {
            return Result.Fail("A system menu cannot be deleted.");
        }

        _menuRepository.Remove(menu);
        await _menuRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result<IList<MenuItemForm>>> AddItems(long menuId, IList<MenuItemForm> items)
    {
        var menu = await _menuRepository.Query().Include(x => x.MenuItems).FirstOrDefaultAsync(x => x.Id == menuId);
        if (menu == null)
        {
            return Result.Fail<IList<MenuItemForm>>(ResultErrors.NotFound);
        }

        var added = items.Select(item => new MenuItem
        {
            Menu = menu,
            CustomLink = item.CustomLink,
            Name = item.Name,
            EntityId = item.EntityId,
            ParentId = item.ParentId,
            DisplayOrder = item.DisplayOrder,
        }).ToList();

        foreach (var menuItem in added)
        {
            menu.MenuItems.Add(menuItem);
        }

        await _menuRepository.SaveChangesAsync();
        IList<MenuItemForm> result = [.. added.Select(x => new MenuItemForm { Id = x.Id, EntityId = x.EntityId, Name = x.Name, CustomLink = x.CustomLink })];
        return Result.Ok(result);
    }

    public async Task<Result> DeleteItem(long itemId)
    {
        var menuItem = await _menuItemRepository.Query().FirstOrDefaultAsync(x => x.Id == itemId);
        if (menuItem == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        _menuItemRepository.Remove(menuItem);
        await _menuItemRepository.SaveChangesAsync();
        return Result.Ok();
    }
}

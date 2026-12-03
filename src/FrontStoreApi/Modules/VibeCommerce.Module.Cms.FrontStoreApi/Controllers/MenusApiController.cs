using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Cms.Models;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Cms.FrontStoreApi.Controllers
{
    [Route(Prefix + "/menus")]
    public class MenusApiController : StoreApiControllerBase
    {
        private readonly IRepository<Menu> _menuRepository;
        private readonly IContentLocalizationService _contentLocalizationService;

        public MenusApiController(IRepository<Menu> menuRepository, IContentLocalizationService contentLocalizationService)
        {
            _menuRepository = menuRepository;
            _contentLocalizationService = contentLocalizationService;
        }

        public class MenuItemDto
        {
            public long Id { get; set; }

            public string Name { get; set; }

            /// <summary>"/{slug}" for linked pages, products, categories…; the raw URL for custom links.</summary>
            public string Link { get; set; }

            /// <summary>"Category", "Page", "Product"… (null for custom links) — resolve with GET store/v1/slugs/{slug}.</summary>
            public string EntityType { get; set; }

            public long? EntityId { get; set; }

            public IList<MenuItemDto> Children { get; set; } = new List<MenuItemDto>();
        }

        [HttpGet]
        public async Task<IActionResult> List() =>
            Ok(await _menuRepository.Query().Where(x => x.IsPublished).OrderBy(x => x.Name).Select(x => new { x.Id, x.Name }).ToListAsync());

        /// <summary>A published menu as a tree of items in display order.</summary>
        [HttpGet("{id:long}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Get(long id)
        {
            var menu = await _menuRepository.Query().Include(x => x.MenuItems).ThenInclude(m => m.Entity).FirstOrDefaultAsync(x => x.Id == id && x.IsPublished);
            if (menu == null)
            {
                return NotFound();
            }

            var translators = menu.MenuItems
                .Where(x => x.Entity?.EntityTypeId != null)
                .Select(x => x.Entity.EntityTypeId)
                .Distinct()
                .ToDictionary(k => k, v => _contentLocalizationService.GetLocalizationFunction(entityType: v));

            return Ok(new
            {
                menu.Id,
                menu.Name,
                Items = menu.MenuItems.Where(x => !x.ParentId.HasValue).OrderBy(x => x.DisplayOrder).Select(x => Map(x, translators)).ToList()
            });
        }

        private MenuItemDto Map(MenuItem item, Dictionary<string, Func<long, string, string, string>> translators)
        {
            // Custom links are translated on the menu item; linked items use their entity's translation.
            var name = item.Entity == null
                ? _contentLocalizationService.GetLocalizedProperty(nameof(MenuItem), item.Id, nameof(item.Name), item.Name)
                : translators[item.Entity.EntityTypeId](item.Entity.EntityId, nameof(item.Entity.Name), item.Entity.Name);

            return new MenuItemDto
            {
                Id = item.Id,
                Name = name,
                Link = item.Entity == null ? item.CustomLink : $"/{item.Entity.Slug}",
                EntityType = item.Entity?.EntityTypeId,
                EntityId = item.Entity?.EntityId,
                Children = item.Children.OrderBy(x => x.DisplayOrder).Select(x => Map(x, translators)).ToList()
            };
        }
    }
}

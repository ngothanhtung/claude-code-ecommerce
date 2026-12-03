using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.FrontStoreApi.ViewModels;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.News.Models;

namespace VibeCommerce.Module.News.FrontStoreApi.Controllers
{
    [Route(Prefix)]
    public class NewsApiController : StoreApiControllerBase
    {
        private readonly IRepository<NewsItem> _newsItemRepository;
        private readonly IRepository<NewsCategory> _newsCategoryRepository;
        private readonly IMediaService _mediaService;
        private readonly IContentLocalizationService _contentLocalizationService;

        public NewsApiController(IRepository<NewsItem> newsItemRepository, IRepository<NewsCategory> newsCategoryRepository, IMediaService mediaService, IContentLocalizationService contentLocalizationService)
        {
            _newsItemRepository = newsItemRepository;
            _newsCategoryRepository = newsCategoryRepository;
            _mediaService = mediaService;
            _contentLocalizationService = contentLocalizationService;
        }

        public class NewsSummaryDto
        {
            public long Id { get; set; }

            public string Name { get; set; }

            public string Slug { get; set; }

            public string ShortContent { get; set; }

            public string ThumbnailUrl { get; set; }

            public DateTimeOffset PublishedOn { get; set; }
        }

        /// <summary>Published news, newest first, optionally of one category.</summary>
        [HttpGet("news")]
        public async Task<PagedResult<NewsSummaryDto>> List([FromQuery] long? category, [FromQuery] int page = 1, [FromQuery] int pageSize = 12)
        {
            pageSize = Math.Clamp(pageSize, 1, 100);
            var query = _newsItemRepository.Query().Where(x => x.IsPublished && !x.IsDeleted);
            if (category.HasValue)
            {
                query = query.Where(x => x.Categories.Any(c => c.CategoryId == category.Value));
            }

            var total = await query.CountAsync();
            page = Math.Min(Math.Max(page, 1), Math.Max((int)Math.Ceiling(total / (double)pageSize), 1));
            var items = await query.Include(x => x.ThumbnailImage)
                .OrderByDescending(x => x.CreatedOn).ThenByDescending(x => x.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .ToListAsync();

            var name = _contentLocalizationService.GetLocalizationFunction<NewsItem>();
            return new PagedResult<NewsSummaryDto>
            {
                Total = total,
                Page = page,
                PageSize = pageSize,
                Items = items.Select(x => new NewsSummaryDto
                {
                    Id = x.Id,
                    Name = name(x.Id, nameof(x.Name), x.Name),
                    Slug = x.Slug,
                    ShortContent = name(x.Id, nameof(x.ShortContent), x.ShortContent),
                    ThumbnailUrl = x.ThumbnailImage == null ? null : AbsoluteUrl(_mediaService.GetThumbnailUrl(x.ThumbnailImage)),
                    PublishedOn = x.PublishedOn ?? x.CreatedOn
                }).ToList()
            };
        }

        /// <summary>A published news item; <c>fullContent</c> is sanitised HTML.</summary>
        [HttpGet("news/{id:long}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Get(long id)
        {
            var item = await _newsItemRepository.Query()
                .Include(x => x.ThumbnailImage)
                .Include(x => x.Categories).ThenInclude(c => c.Category)
                .FirstOrDefaultAsync(x => x.Id == id && x.IsPublished && !x.IsDeleted);
            if (item == null)
            {
                return NotFound();
            }

            return Ok(new
            {
                item.Id,
                Name = _contentLocalizationService.GetLocalizedProperty(item, nameof(item.Name), item.Name),
                item.Slug,
                ShortContent = _contentLocalizationService.GetLocalizedProperty(item, nameof(item.ShortContent), item.ShortContent),
                FullContent = _contentLocalizationService.GetLocalizedProperty(item, nameof(item.FullContent), item.FullContent),
                ThumbnailUrl = item.ThumbnailImage == null ? null : AbsoluteUrl(_mediaService.GetThumbnailUrl(item.ThumbnailImage)),
                PublishedOn = item.PublishedOn ?? item.CreatedOn,
                Categories = item.Categories.Where(c => c.Category.IsPublished && !c.Category.IsDeleted).Select(c => new { c.Category.Id, c.Category.Name, c.Category.Slug }),
                Meta = new { Title = item.MetaTitle, Keywords = item.MetaKeywords, Description = item.MetaDescription }
            });
        }

        [HttpGet("news-categories")]
        public async Task<IActionResult> Categories()
        {
            var categories = await _newsCategoryRepository.Query().Where(x => x.IsPublished && !x.IsDeleted).OrderByDescending(x => x.DisplayOrder).ThenBy(x => x.Name).ToListAsync();
            var name = _contentLocalizationService.GetLocalizationFunction<NewsCategory>();
            return Ok(categories.Select(c => new { c.Id, Name = name(c.Id, nameof(c.Name), c.Name), c.Slug }));
        }
    }
}

using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.News.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.News.Models;

namespace VibeCommerce.Module.News.FrontStoreWeb.Controllers;

[Area("News")]
[ApiExplorerSettings(IgnoreApi = true)]
public class NewsItemController(IRepository<NewsItem> newsItemRepository,
     IRepository<NewsCategory> newsCategoryRepository,
    IMediaService mediaService,
    IConfiguration config,
    IContentLocalizationService contentLocalizationService) : Controller
{
    private readonly IRepository<NewsItem> _newsItemRepository = newsItemRepository;
    private readonly IRepository<NewsCategory> _newsCategoryRepository = newsCategoryRepository;
    private readonly IMediaService _mediaService = mediaService;
    private readonly IContentLocalizationService _contentLocalizationService = contentLocalizationService;
    private int _pageSize = config.GetValue<int>("News.PageSize");

    [HttpGet("news")]
    public IActionResult NewsHome(int page)
    {
        var newsCategoryList = _newsCategoryRepository.Query()
            .Where(x => !x.IsDeleted && x.IsPublished)
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name)
            .Select(x => new NewsCategoryVm()
            {
                Id = x.Id,
                Name = x.Name,
                Slug = x.Slug
            })
            .ToList();

        var model = new NewsVm()
        {
            NewsCategory = newsCategoryList
        };

        var query = _newsItemRepository.Query()
            .Where(x => !x.IsDeleted && x.IsPublished)
            .OrderByDescending(x => x.CreatedOn);

        model.TotalItem = query.Count();
        var currentPageNum = page <= 0 ? 1 : page;
        var offset = (_pageSize * currentPageNum) - _pageSize;
        while (currentPageNum > 1 && offset >= model.TotalItem)
        {
            currentPageNum--;
            offset = (_pageSize * currentPageNum) - _pageSize;
        }

        model.NewsItem = [.. query.Include(x => x.ThumbnailImage).Select(x => new NewsItemThumbnail()
        {
            Id = x.Id,
            Name = x.Name,
            ShortContent = x.ShortContent,
            ImageUrl = x.ThumbnailImage == null ? null : _mediaService.GetMediaUrl(x.ThumbnailImage),
            PublishedOn = x.CreatedOn,
            Slug = x.Slug
        })
        .Skip(offset)
        .Take(_pageSize)];

        Localize(model);
        model.PageSize = _pageSize;
        model.Page = currentPageNum;
        return View(model);
    }

    public IActionResult NewsItemDetail(long id)
    {
        var newsItem = _newsItemRepository.Query()
            .Include(x => x.ThumbnailImage)
            .Include(x => x.Categories).ThenInclude(x => x.Category)
            .FirstOrDefault(x => x.Id == id && x.IsPublished && !x.IsDeleted);

        if (newsItem == null)
        {
            return Redirect("~/Error/FindNotFound");
        }

        var model = new NewsItemVm()
        {
            Id = newsItem.Id,
            Name = _contentLocalizationService.GetLocalizedProperty(newsItem, nameof(newsItem.Name), newsItem.Name),
            ShortContent = _contentLocalizationService.GetLocalizedProperty(newsItem, nameof(newsItem.ShortContent), newsItem.ShortContent),
            FullContent = _contentLocalizationService.GetLocalizedProperty(newsItem, nameof(newsItem.FullContent), newsItem.FullContent),
            ThumbnailImageUrl = newsItem.ThumbnailImage == null ? null : _mediaService.GetMediaUrl(newsItem.ThumbnailImage),
            PublishedOn = newsItem.CreatedOn,
            MetaTitle = newsItem.MetaTitle,
            MetaDescription = newsItem.MetaDescription,
            Categories = [.. newsItem.Categories
                .Where(x => x.Category is { IsDeleted: false, IsPublished: true })
                .OrderBy(x => x.Category.DisplayOrder)
                .Select(x => new NewsCategoryVm
                {
                    Id = x.CategoryId,
                    Slug = x.Category.Slug,
                    Name = _contentLocalizationService.GetLocalizedProperty(nameof(NewsCategory), x.CategoryId, nameof(NewsCategory.Name), x.Category.Name)
                })]
        };

        return View(model);
    }
        /// <summary>Category names and item summaries in the request language (content translations).</summary>
    private void Localize(NewsVm model)
    {
        foreach (var category in model.NewsCategory ?? Enumerable.Empty<NewsCategoryVm>())
        {
            category.Name = _contentLocalizationService.GetLocalizedProperty(nameof(NewsCategory), category.Id, nameof(NewsCategory.Name), category.Name);
        }

        if (model.CurrentNewsCategory != null)
        {
            model.CurrentNewsCategory.Name = _contentLocalizationService.GetLocalizedProperty(nameof(NewsCategory), model.CurrentNewsCategory.Id, nameof(NewsCategory.Name), model.CurrentNewsCategory.Name);
        }

        foreach (var item in model.NewsItem ?? Enumerable.Empty<NewsItemThumbnail>())
        {
            item.Name = _contentLocalizationService.GetLocalizedProperty(nameof(NewsItem), item.Id, nameof(NewsItem.Name), item.Name);
            item.ShortContent = _contentLocalizationService.GetLocalizedProperty(nameof(NewsItem), item.Id, nameof(NewsItem.ShortContent), item.ShortContent);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.News.BackOffice.ViewModels;
using VibeCommerce.Module.News.Models;
using VibeCommerce.Module.News.Services;

namespace VibeCommerce.Module.News.BackOffice.Services;

/// <summary>News categories and news items (HTML sanitised, thumbnail uploads).</summary>
public interface INewsAdminService
{
    Task<IList<NewsCategoryListItem>> GetCategories();

    Task<NewsCategoryForm> GetCategory(long id);

    Task<long> CreateCategory(NewsCategoryForm model);

    Task<Result> UpdateCategory(long id, NewsCategoryForm model);

    Task<Result> DeleteCategory(long id);

    SmartTableResult<NewsItemListItem> GetItemGrid(SmartTableParam param);

    Task<NewsItemForm> GetItem(long id);

    Task<long> CreateItem(NewsItemForm model);

    Task<Result> UpdateItem(long id, NewsItemForm model);

    Task<Result> DeleteItem(long id);
}

public class NewsAdminService(
    IRepository<NewsCategory> categoryRepository,
    INewsCategoryService categoryService,
    IRepository<NewsItem> newsItemRepository,
    INewsItemService newsItemService,
    IMediaService mediaService,
    IMediaUploadService mediaUpload,
    IBackOfficeContext backOffice) : INewsAdminService
{
    private readonly IRepository<NewsCategory> _categoryRepository = categoryRepository;
    private readonly INewsCategoryService _categoryService = categoryService;
    private readonly IRepository<NewsItem> _newsItemRepository = newsItemRepository;
    private readonly INewsItemService _newsItemService = newsItemService;
    private readonly IMediaService _mediaService = mediaService;
    private readonly IMediaUploadService _mediaUpload = mediaUpload;
    private readonly IBackOfficeContext _backOffice = backOffice;

    public async Task<IList<NewsCategoryListItem>> GetCategories() =>
        await _categoryRepository.Query()
            .Where(x => !x.IsDeleted)
            .Select(x => new NewsCategoryListItem(x.Id, x.Name, x.Slug, x.MetaTitle, x.MetaKeywords, x.MetaDescription, x.Description, x.DisplayOrder, x.IsPublished, x.IsDeleted))
            .ToListAsync();

    public Task<NewsCategoryForm> GetCategory(long id) =>
        _categoryRepository.Query().Where(x => x.Id == id).Select(x => new NewsCategoryForm
        {
            Id = x.Id,
            Name = x.Name,
            Slug = x.Slug,
            MetaTitle = x.MetaTitle,
            MetaKeywords = x.MetaKeywords,
            MetaDescription = x.MetaDescription,
            IsPublished = x.IsPublished
        }).FirstOrDefaultAsync();

    public async Task<long> CreateCategory(NewsCategoryForm model)
    {
        var category = new NewsCategory();
        Apply(model, category);
        await _categoryService.Create(category);
        return category.Id;
    }

    public async Task<Result> UpdateCategory(long id, NewsCategoryForm model)
    {
        var category = await _categoryRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (category == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        Apply(model, category);
        await _categoryService.Update(category);
        return Result.Ok();
    }

    public async Task<Result> DeleteCategory(long id)
    {
        var category = await _categoryRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (category == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        await _categoryService.Delete(category);
        return Result.Ok();
    }

    public SmartTableResult<NewsItemListItem> GetItemGrid(SmartTableParam param)
    {
        var query = _newsItemRepository.Query().Where(x => !x.IsDeleted);

        var filter = param.ReadFilter<NewsItemGridFilter>();
        if (!string.IsNullOrWhiteSpace(filter.Name))
        {
            query = query.WhereContainsText(x => x.Name, filter.Name);
        }

        if (filter.Status.Count > 0)
        {
            var published = filter.Status.Contains("published");
            var draft = filter.Status.Contains("draft");
            query = query.Where(x => (published && x.IsPublished) || (draft && !x.IsPublished));
        }

        if (filter.CategoryIds.Count > 0)
        {
            query = query.Where(x => x.Categories.Any(c => filter.CategoryIds.Contains(c.CategoryId)));
        }

        query = query.WhereInDateRange(x => x.CreatedOn, filter.Created);

        return query.ToSmartTableResult(param, x => new NewsItemListItem(x.Id, x.Name, x.Slug, x.IsPublished, x.CreatedOn));
    }

    public async Task<NewsItemForm> GetItem(long id)
    {
        var newsItem = await _newsItemRepository.Query()
            .Include(x => x.ThumbnailImage)
            .Include(x => x.Categories)
            .FirstOrDefaultAsync(x => x.Id == id);

        return newsItem == null ? null : new NewsItemForm
        {
            Name = newsItem.Name,
            Id = newsItem.Id,
            Slug = newsItem.Slug,
            MetaTitle = newsItem.MetaTitle,
            MetaKeywords = newsItem.MetaKeywords,
            MetaDescription = newsItem.MetaDescription,
            ShortContent = newsItem.ShortContent,
            FullContent = newsItem.FullContent,
            IsPublished = newsItem.IsPublished,
            ThumbnailImageUrl = _mediaService.GetThumbnailUrl(newsItem.ThumbnailImage),
            NewsCategoryIds = [.. newsItem.Categories.Select(x => x.CategoryId)]
        };
    }

    public async Task<long> CreateItem(NewsItemForm model)
    {
        var currentUser = await _backOffice.GetUser();
        var newsItem = new NewsItem { CreatedBy = currentUser, LatestUpdatedBy = currentUser };
        Apply(model, newsItem);

        foreach (var categoryId in model.NewsCategoryIds)
        {
            newsItem.AddNewsItemCategory(new NewsItemCategory { CategoryId = categoryId });
        }

        await SaveThumbnail(model.ThumbnailImage, newsItem);
        await _newsItemService.Create(newsItem);
        return newsItem.Id;
    }

    public async Task<Result> UpdateItem(long id, NewsItemForm model)
    {
        var newsItem = await _newsItemRepository.Query()
            .Include(x => x.ThumbnailImage)
            .Include(x => x.Categories)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (newsItem == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        Apply(model, newsItem);
        newsItem.LatestUpdatedOn = DateTimeOffset.UtcNow;
        newsItem.LatestUpdatedBy = await _backOffice.GetUser();

        foreach (var categoryId in model.NewsCategoryIds.Where(categoryId => newsItem.Categories.All(x => x.CategoryId != categoryId)))
        {
            newsItem.AddNewsItemCategory(new NewsItemCategory { CategoryId = categoryId });
        }

        foreach (var removed in newsItem.Categories.Where(x => !model.NewsCategoryIds.Contains(x.CategoryId)).ToList())
        {
            removed.NewsItem = null;
            newsItem.Categories.Remove(removed);
        }

        if (model.ThumbnailImage != null && newsItem.ThumbnailImage != null)
        {
            await _mediaService.DeleteMediaAsync(newsItem.ThumbnailImage);
        }

        await SaveThumbnail(model.ThumbnailImage, newsItem);
        await _newsItemService.Update(newsItem);
        return Result.Ok();
    }

    public async Task<Result> DeleteItem(long id)
    {
        var newsItem = await _newsItemRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (newsItem == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        await _newsItemService.Delete(newsItem);
        return Result.Ok();
    }

    private static void Apply(NewsCategoryForm model, NewsCategory category)
    {
        category.Name = model.Name;
        category.Slug = model.Slug;
        category.MetaTitle = model.MetaTitle;
        category.MetaKeywords = model.MetaKeywords;
        category.MetaDescription = model.MetaDescription;
        category.IsPublished = model.IsPublished;
    }

    private static void Apply(NewsItemForm model, NewsItem newsItem)
    {
        newsItem.Name = model.Name;
        newsItem.Slug = model.Slug;
        newsItem.MetaTitle = model.MetaTitle;
        newsItem.MetaKeywords = model.MetaKeywords;
        newsItem.MetaDescription = model.MetaDescription;
        newsItem.ShortContent = HtmlContent.Sanitize(model.ShortContent);
        newsItem.FullContent = HtmlContent.Sanitize(model.FullContent);
        newsItem.IsPublished = model.IsPublished;
    }

    private async Task SaveThumbnail(IFormFile image, NewsItem newsItem)
    {
        if (image == null)
        {
            return;
        }

        var fileName = await _mediaUpload.Save(image);
        if (newsItem.ThumbnailImage != null)
        {
            newsItem.ThumbnailImage.FileName = fileName;
        }
        else
        {
            newsItem.ThumbnailImage = new Media { FileName = fileName };
        }
    }
}

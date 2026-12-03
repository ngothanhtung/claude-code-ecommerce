using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Catalog.BackOffice.ViewModels;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Catalog.BackOffice.Services;

/// <summary>Categories (tree, thumbnail, translations) and the products placed in them.</summary>
public interface ICategoryAdminService
{
    Task<IList<CategoryListItem>> GetAll();

    Task<CategoryForm> Get(long id);

    Task<long> Create(CategoryForm model);

    /// <summary>Fails when the new parent is the category itself or one of its descendants.</summary>
    Task<Result> Update(long id, CategoryForm model);

    /// <summary>Fails while the category has (non-deleted) children.</summary>
    Task<Result> Delete(long id);

    SmartTableResult<CategoryProductItem> GetProducts(long id, SmartTableParam param);

    /// <summary>Featured flag and display order of a product in a category.</summary>
    Task<Result> UpdateProduct(long productCategoryId, ProductCategoryForm model);

    Task<CategoryTranslationForm> GetTranslation(long id, string culture);

    Task<Result> SaveTranslation(long id, string culture, CategoryTranslationForm model);
}

public class CategoryAdminService(
    IRepository<Category> categoryRepository,
    IRepository<ProductCategory> productCategoryRepository,
    ICategoryService categoryService,
    IMediaService mediaService,
    IMediaUploadService mediaUpload,
    ITranslationAdminService translations) : ICategoryAdminService
{
    private readonly IRepository<Category> _categoryRepository = categoryRepository;
    private readonly IRepository<ProductCategory> _productCategoryRepository = productCategoryRepository;
    private readonly ICategoryService _categoryService = categoryService;
    private readonly IMediaService _mediaService = mediaService;
    private readonly IMediaUploadService _mediaUpload = mediaUpload;
    private readonly ITranslationAdminService _translations = translations;

    public Task<IList<CategoryListItem>> GetAll() => _categoryService.GetAll();

    public async Task<CategoryForm> Get(long id)
    {
        var category = await _categoryRepository.Query().Include(x => x.ThumbnailImage).FirstOrDefaultAsync(x => x.Id == id);
        return category == null ? null : new CategoryForm
        {
            Id = category.Id,
            Name = category.Name,
            Slug = category.Slug,
            MetaTitle = category.MetaTitle,
            MetaKeywords = category.MetaKeywords,
            MetaDescription = category.MetaDescription,
            DisplayOrder = category.DisplayOrder,
            Description = category.Description,
            ParentId = category.ParentId,
            IncludeInMenu = category.IncludeInMenu,
            IsPublished = category.IsPublished,
            ThumbnailImageUrl = _mediaService.GetThumbnailUrl(category.ThumbnailImage),
        };
    }

    public async Task<long> Create(CategoryForm model)
    {
        var category = new Category();
        Apply(model, category);
        await SaveThumbnail(category, model);
        await _categoryService.Create(category);
        return category.Id;
    }

    public async Task<Result> Update(long id, CategoryForm model)
    {
        var category = await _categoryRepository.Query().Include(x => x.ThumbnailImage).FirstOrDefaultAsync(x => x.Id == id);
        if (category == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        Apply(model, category);
        if (category.ParentId.HasValue && await HaveCircularNesting(category.Id, category.ParentId.Value))
        {
            return Result.Fail("Parent category cannot be itself children");
        }

        await SaveThumbnail(category, model);
        await _categoryService.Update(category);
        return Result.Ok();
    }

    public async Task<Result> Delete(long id)
    {
        var category = await _categoryRepository.Query().Include(x => x.Children).FirstOrDefaultAsync(x => x.Id == id);
        if (category == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (category.Children.Any(x => !x.IsDeleted))
        {
            return Result.Fail("Please make sure this category contains no children");
        }

        await _categoryService.Delete(category);
        return Result.Ok();
    }

    public SmartTableResult<CategoryProductItem> GetProducts(long id, SmartTableParam param)
    {
        var query = _productCategoryRepository.Query()
            .Where(x => x.CategoryId == id && !x.Product.IsDeleted && x.Product.IsVisibleIndividually);

        var search = param.ReadFilter<CategoryProductGridSearch>();
        if (!string.IsNullOrWhiteSpace(search.Name))
        {
            query = query.WhereContainsText(x => x.Product.Name, search.Name);
        }

        if (search.IsPublished is { } isPublished)
        {
            query = query.Where(x => x.Product.IsPublished == isPublished);
        }

        return query.ToSmartTableResult(param, x => new CategoryProductItem(x.Id, x.Product.Name, x.IsFeaturedProduct, x.DisplayOrder, x.Product.IsPublished));
    }

    public async Task<Result> UpdateProduct(long productCategoryId, ProductCategoryForm model)
    {
        var productCategory = await _productCategoryRepository.Query().FirstOrDefaultAsync(x => x.Id == productCategoryId);
        if (productCategory == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        productCategory.IsFeaturedProduct = model.IsFeaturedProduct;
        productCategory.DisplayOrder = model.DisplayOrder;
        await _productCategoryRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<CategoryTranslationForm> GetTranslation(long id, string culture)
    {
        var category = await _categoryRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (category == null)
        {
            return null;
        }

        var translated = await _translations.Get(nameof(Category), id, culture);
        return new CategoryTranslationForm
        {
            DefaultCultureName = category.Name,
            Name = translated.Or(nameof(Category.Name), null),
            Description = translated.Or(nameof(Category.Description), null)
        };
    }

    public async Task<Result> SaveTranslation(long id, string culture, CategoryTranslationForm model)
    {
        if (!await _categoryRepository.Query().AnyAsync(x => x.Id == id))
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        await _translations.Save(nameof(Category), id, culture, new Dictionary<string, string>
        {
            [nameof(Category.Name)] = model.Name,
            [nameof(Category.Description)] = HtmlContent.Sanitize(model.Description)
        });
        return Result.Ok();
    }

    private static void Apply(CategoryForm model, Category category)
    {
        category.Name = model.Name;
        category.Slug = model.Slug;
        category.MetaTitle = model.MetaTitle;
        category.MetaKeywords = model.MetaKeywords;
        category.MetaDescription = model.MetaDescription;
        category.Description = HtmlContent.Sanitize(model.Description);
        category.DisplayOrder = model.DisplayOrder;
        category.ParentId = model.ParentId;
        category.IncludeInMenu = model.IncludeInMenu;
        category.IsPublished = model.IsPublished;
    }

    private async Task SaveThumbnail(Category category, CategoryForm model)
    {
        if (model.ThumbnailImage == null)
        {
            return;
        }

        var fileName = await _mediaUpload.Save(model.ThumbnailImage);
        if (category.ThumbnailImage != null)
        {
            category.ThumbnailImage.FileName = fileName;
        }
        else
        {
            category.ThumbnailImage = new Media { FileName = fileName };
        }
    }

    private async Task<bool> HaveCircularNesting(long childId, long parentId)
    {
        if (parentId == childId)
        {
            return true;
        }

        var parentCategoryId = (await _categoryRepository.Query().FirstOrDefaultAsync(x => x.Id == parentId))?.ParentId;
        while (parentCategoryId.HasValue)
        {
            if (parentCategoryId.Value == childId)
            {
                return true;
            }

            parentCategoryId = (await _categoryRepository.Query().FirstAsync(x => x.Id == parentCategoryId)).ParentId;
        }

        return false;
    }
}

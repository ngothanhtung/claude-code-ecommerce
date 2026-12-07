using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Helpers;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Catalog.BackOffice.ViewModels;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;

namespace VibeCommerce.Module.Catalog.BackOffice.Services;

/// <summary>
/// Products of the back office: list, detail, create/update (options, variations, attributes, categories,
/// related and cross-sell links, images and documents, price history), publish toggle, delete, clone and
/// translations. Vendors only manage their own products.
/// </summary>
public interface IProductAdminService
{
    /// <summary>Up to 5 orderable simple products matching a name (order and cart-rule pickers).</summary>
    Task<IList<Option<long>>> QuickSearch(string name);

    Task<SmartTableResult<ProductListItem>> GetGrid(SmartTableParam param);

    Task<Result<ProductVm>> Get(long id);

    /// <summary>Creates the product from the form (uploaded files already bound on it) and returns its id.</summary>
    Task<Result<long>> Create(ProductForm model);

    /// <summary>Updates the product; options, variations, links, attributes and categories missing from the form are removed.</summary>
    Task<Result> Update(long id, ProductForm model);

    /// <summary>Publishes or unpublishes the product.</summary>
    Task<Result> TogglePublished(long id);

    Task<Result> Delete(long id);

    Task<ProductCloneFormVm> GetCloneForm(long id);

    /// <summary>Copies the product (attributes, categories) under a new name and slug; returns the copy's id.</summary>
    Task<Result<long>> Clone(ProductCloneFormVm model);

    Task<ProductTranslationForm> GetTranslation(long id, string culture);

    Task<Result> SaveTranslation(long id, string culture, ProductTranslationForm model);
}

public class ProductAdminService(
    IRepository<Product> productRepository,
    IMediaService mediaService,
    IMediaUploadService mediaUpload,
    IProductService productService,
    IRepository<ProductLink> productLinkRepository,
    IRepository<ProductCategory> productCategoryRepository,
    IRepository<ProductOptionValue> productOptionValueRepository,
    IRepository<ProductAttributeValue> productAttributeValueRepository,
    IRepository<ProductMedia> productMediaRepository,
    IRepository<Category> categoryRepository,
    IRepository<Vendor> vendorRepository,
    IBackOfficeContext backOffice,
    ITranslationAdminService translations) : IProductAdminService
{
    private readonly IMediaService _mediaService = mediaService;
    private readonly IMediaUploadService _mediaUpload = mediaUpload;
    private readonly IRepository<ProductAttributeValue> _productAttributeValueRepository = productAttributeValueRepository;
    private readonly IRepository<ProductCategory> _productCategoryRepository = productCategoryRepository;
    private readonly IRepository<ProductLink> _productLinkRepository = productLinkRepository;
    private readonly IRepository<ProductOptionValue> _productOptionValueRepository = productOptionValueRepository;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IProductService _productService = productService;
    private readonly IRepository<ProductMedia> _productMediaRepository = productMediaRepository;
    private readonly IRepository<Category> _categoryRepository = categoryRepository;
    private readonly IRepository<Vendor> _vendorRepository = vendorRepository;
    private readonly IBackOfficeContext _backOffice = backOffice;
    private readonly ITranslationAdminService _translations = translations;

    public async Task<IList<Option<long>>> QuickSearch(string name)
    {
        var query = _productRepository.Query().Where(x => !x.IsDeleted && !x.HasOptions && x.IsAllowToOrder);
        if (!string.IsNullOrWhiteSpace(name))
        {
            query = query.WhereContainsText(x => x.Name, name);
        }

        return await query.Take(5).Select(x => new Option<long>(x.Id, x.Name)).ToListAsync();
    }

    public async Task<SmartTableResult<ProductListItem>> GetGrid(SmartTableParam param)
    {
        var query = _productRepository.Query().Where(x => !x.IsDeleted);

        query = await ApplyFilter(query, param.ReadFilter<ProductGridFilter>());

        var gridData = query.ToSmartTableResult(
            param,
            x => new ProductListItem
            {
                Id = x.Id,
                Name = x.Name,
                HasOptions = x.HasOptions,
                IsVisibleIndividually = x.IsVisibleIndividually,
                IsFeatured = x.IsFeatured,
                IsAllowToOrder = x.IsAllowToOrder,
                IsCallForPricing = x.IsCallForPricing,
                StockQuantity = x.ProductLinks.Any(l => l.LinkType == ProductLinkType.Super && !l.LinkedProduct.IsDeleted)
                    ? x.ProductLinks.Where(l => l.LinkType == ProductLinkType.Super && !l.LinkedProduct.IsDeleted).Sum(l => l.LinkedProduct.StockQuantity)
                    : x.StockQuantity,
                CreatedOn = x.CreatedOn,
                IsPublished = x.IsPublished,
                Sku = x.Sku,
                Price = x.Price,
                ThumbnailImageUrl = x.ThumbnailImage == null ? null : x.ThumbnailImage.FileName,
                CategoryNames = x.Categories.OrderBy(c => c.Category.Name).Select(c => c.Category.Name).ToList(),
                VariantCount = x.ProductLinks.Count(l => l.LinkType == ProductLinkType.Super && !l.LinkedProduct.IsDeleted)
            });

        foreach (var item in gridData.Items)
        {
            item.ThumbnailImageUrl = item.ThumbnailImageUrl == null ? null : _mediaService.GetMediaUrl(item.ThumbnailImageUrl);
        }

        return gridData;
    }

    public async Task<Result<ProductVm>> Get(long id)
    {
        var product = await _productRepository.Query()
            .Include(x => x.ThumbnailImage)
            .Include(x => x.Medias).ThenInclude(m => m.Media)
            .Include(x => x.ProductLinks).ThenInclude(p => p.LinkedProduct).ThenInclude(m => m.ThumbnailImage)
            // Each variation's option values (Color = Black, Size = M); without this the admin sees no option columns.
            .Include(x => x.ProductLinks).ThenInclude(p => p.LinkedProduct).ThenInclude(m => m.OptionCombinations).ThenInclude(c => c.Option)
            .Include(x => x.OptionValues).ThenInclude(o => o.Option)
            .Include(x => x.AttributeValues).ThenInclude(a => a.Attribute).ThenInclude(g => g.Group)
            .Include(x => x.Categories)
            .FirstOrDefaultAsync(x => x.Id == id);

        var access = await CheckAccess(product);
        if (!access.Success)
        {
            return Result.Fail<ProductVm>(access.Error);
        }

        var productVm = new ProductVm
        {
            Id = product.Id,
            Name = product.Name,
            Slug = product.Slug,
            MetaTitle = product.MetaTitle,
            MetaKeywords = product.MetaKeywords,
            MetaDescription = product.MetaDescription,
            Sku = product.Sku,
            Gtin = product.Gtin,
            ShortDescription = product.ShortDescription,
            Description = product.Description,
            Specification = product.Specification,
            OldPrice = product.OldPrice,
            Price = product.Price,
            SpecialPrice = product.SpecialPrice,
            SpecialPriceStart = product.SpecialPriceStart,
            SpecialPriceEnd = product.SpecialPriceEnd,
            IsFeatured = product.IsFeatured,
            IsPublished = product.IsPublished,
            IsCallForPricing = product.IsCallForPricing,
            IsAllowToOrder = product.IsAllowToOrder,
            IsGiftCard = product.IsGiftCard,
            GiftCardType = product.GiftCardType,
            Weight = product.Weight,
            CategoryIds = [.. product.Categories.Select(x => x.CategoryId)],
            ThumbnailImageUrl = _mediaService.GetThumbnailUrl(product.ThumbnailImage),
            BrandId = product.BrandId,
            TaxClassId = product.TaxClassId,
            VendorId = product.VendorId,
            StockTrackingIsEnabled = product.StockTrackingIsEnabled,
            StockQuantity = product.StockQuantity
        };

        foreach (var productMedia in product.Medias.Where(x => x.Media.MediaType == MediaType.Image))
        {
            productVm.ProductImages.Add(new ProductMediaVm { Id = productMedia.Id, MediaUrl = _mediaService.GetThumbnailUrl(productMedia.Media) });
        }

        foreach (var productMedia in product.Medias.Where(x => x.Media.MediaType == MediaType.File))
        {
            productVm.ProductDocuments.Add(new ProductMediaVm
            {
                Id = productMedia.Id,
                Caption = productMedia.Media.Caption,
                MediaUrl = _mediaService.GetMediaUrl(productMedia.Media)
            });
        }

        productVm.Options = [.. product.OptionValues.OrderBy(x => x.SortIndex).Select(x =>
            new ProductOptionVm
            {
                Id = x.OptionId,
                Name = x.Option.Name,
                DisplayType = x.DisplayType,
                Values = VibeJson.Deserialize<IList<ProductOptionValueVm>>(x.Value)
            })];

        foreach (var variation in product.ProductLinks.Where(x => x.LinkType == ProductLinkType.Super).Select(x => x.LinkedProduct).Where(x => !x.IsDeleted).OrderBy(x => x.Id))
        {
            productVm.Variations.Add(new ProductVariationVm
            {
                Id = variation.Id,
                Name = variation.Name,
                Sku = variation.Sku,
                Gtin = variation.Gtin,
                Price = variation.Price,
                OldPrice = variation.OldPrice,
                StockQuantity = variation.StockQuantity,
                NormalizedName = variation.NormalizedName,
                ThumbnailImageUrl = _mediaService.GetMediaUrl(variation.ThumbnailImage),
                ImageUrls = [.. GetProductImageUrls(variation.Id)],
                OptionCombinations = [.. variation.OptionCombinations.Select(x => new ProductOptionCombinationVm
                {
                    OptionId = x.OptionId,
                    OptionName = x.Option.Name,
                    Value = x.Value,
                    SortIndex = x.SortIndex
                }).OrderBy(x => x.SortIndex)]
            });
        }

        foreach (var relatedProduct in product.ProductLinks.Where(x => x.LinkType == ProductLinkType.Related).Select(x => x.LinkedProduct).Where(x => !x.IsDeleted).OrderBy(x => x.Id))
        {
            productVm.RelatedProducts.Add(ToLinkItem(relatedProduct));
        }

        foreach (var crossSellProduct in product.ProductLinks.Where(x => x.LinkType == ProductLinkType.CrossSell).Select(x => x.LinkedProduct).Where(x => !x.IsDeleted).OrderBy(x => x.Id))
        {
            productVm.CrossSellProducts.Add(ToLinkItem(crossSellProduct));
        }

        productVm.Attributes = [.. product.AttributeValues.Select(x => new ProductAttributeVm
        {
            AttributeValueId = x.Id,
            Id = x.AttributeId,
            Name = x.Attribute.Name,
            GroupName = x.Attribute.Group.Name,
            Value = x.Value
        })];

        return Result.Ok(productVm);
    }

    public async Task<Result<long>> Create(ProductForm model)
    {
        if (await CheckVendor(model.Product.VendorId) is { } vendorProblem)
        {
            return Result.Fail<long>(vendorProblem);
        }

        var currentUser = await _backOffice.GetUser();
        var product = new Product
        {
            Name = model.Product.Name,
            Slug = model.Product.Slug,
            MetaTitle = model.Product.MetaTitle,
            MetaKeywords = model.Product.MetaKeywords,
            MetaDescription = model.Product.MetaDescription,
            Sku = model.Product.Sku,
            Gtin = model.Product.Gtin,
            ShortDescription = HtmlContent.Sanitize(model.Product.ShortDescription),
            Description = HtmlContent.Sanitize(model.Product.Description),
            Specification = HtmlContent.Sanitize(model.Product.Specification),
            Price = model.Product.Price,
            OldPrice = model.Product.OldPrice,
            SpecialPrice = model.Product.SpecialPrice,
            SpecialPriceStart = model.Product.SpecialPriceStart,
            SpecialPriceEnd = model.Product.SpecialPriceEnd,
            IsPublished = model.Product.IsPublished,
            IsFeatured = model.Product.IsFeatured,
            IsCallForPricing = model.Product.IsCallForPricing,
            IsAllowToOrder = model.Product.IsAllowToOrder,
            IsGiftCard = model.Product.IsGiftCard,
            GiftCardType = model.Product.GiftCardType,
            Weight = model.Product.Weight is > 0 ? model.Product.Weight : null,
            BrandId = model.Product.BrandId,
            TaxClassId = model.Product.TaxClassId,
            StockTrackingIsEnabled = model.Product.StockTrackingIsEnabled,
            HasOptions = model.Product.Variations.Any(),
            IsVisibleIndividually = true,
            CreatedBy = currentUser,
            LatestUpdatedBy = currentUser,
            VendorId = model.Product.VendorId
        };

        var optionIndex = 0;
        foreach (var option in model.Product.Options)
        {
            product.AddOptionValue(new ProductOptionValue
            {
                OptionId = option.Id,
                DisplayType = option.DisplayType,
                Value = VibeJson.Serialize(option.Values),
                SortIndex = optionIndex++
            });
        }

        foreach (var attribute in model.Product.Attributes)
        {
            product.AddAttributeValue(new ProductAttributeValue { AttributeId = attribute.Id, Value = attribute.Value });
        }

        foreach (var categoryId in model.Product.CategoryIds)
        {
            product.AddCategory(new ProductCategory { CategoryId = categoryId });
        }

        await SaveProductMedias(model, product);
        await MapProductVariationVmToProduct(currentUser, model, product);
        MapProductLinkVmToProduct(model, product);
        product.PriceHistories.Add(CreatePriceHistory(currentUser, product));

        await _productService.Create(product);
        return Result.Ok(product.Id);
    }

    private async Task<string> CheckVendor(long? vendorId) =>
        vendorId == null || await _vendorRepository.Query().AnyAsync(x => x.Id == vendorId && !x.IsDeleted)
            ? null
            : "Người bán không tồn tại.";

    public async Task<Result> Update(long id, ProductForm model)
    {
        var product = await _productRepository.Query()
            .Include(x => x.ThumbnailImage)
            .Include(x => x.Medias).ThenInclude(m => m.Media)
            .Include(x => x.ProductLinks).ThenInclude(x => x.LinkedProduct).ThenInclude(p => p.ThumbnailImage)
            .Include(x => x.OptionValues).ThenInclude(o => o.Option)
            .Include(x => x.AttributeValues).ThenInclude(a => a.Attribute).ThenInclude(g => g.Group)
            .Include(x => x.Categories)
            .FirstOrDefaultAsync(x => x.Id == id);

        var access = await CheckAccess(product);
        if (!access.Success)
        {
            return access;
        }

        if (product.VendorId != model.Product.VendorId && await CheckVendor(model.Product.VendorId) is { } vendorProblem)
        {
            return Result.Fail(vendorProblem);
        }

        var currentUser = await _backOffice.GetUser();
        var isPriceChanged = product.Price != model.Product.Price ||
            product.OldPrice != model.Product.OldPrice ||
            product.SpecialPrice != model.Product.SpecialPrice ||
            product.SpecialPriceStart != model.Product.SpecialPriceStart ||
            product.SpecialPriceEnd != model.Product.SpecialPriceEnd;

        product.Name = model.Product.Name;
        product.Slug = model.Product.Slug;
        product.MetaTitle = model.Product.MetaTitle;
        product.MetaKeywords = model.Product.MetaKeywords;
        product.MetaDescription = model.Product.MetaDescription;
        product.Sku = model.Product.Sku;
        product.Gtin = model.Product.Gtin;
        product.ShortDescription = HtmlContent.Sanitize(model.Product.ShortDescription);
        product.Description = HtmlContent.Sanitize(model.Product.Description);
        product.Specification = HtmlContent.Sanitize(model.Product.Specification);
        product.Price = model.Product.Price;
        product.OldPrice = model.Product.OldPrice;
        product.SpecialPrice = model.Product.SpecialPrice;
        product.SpecialPriceStart = model.Product.SpecialPriceStart;
        product.SpecialPriceEnd = model.Product.SpecialPriceEnd;
        product.BrandId = model.Product.BrandId;
        product.TaxClassId = model.Product.TaxClassId;
        product.VendorId = model.Product.VendorId;
        product.IsFeatured = model.Product.IsFeatured;
        product.IsPublished = model.Product.IsPublished;
        product.IsCallForPricing = model.Product.IsCallForPricing;
        product.IsAllowToOrder = model.Product.IsAllowToOrder;
        product.IsGiftCard = model.Product.IsGiftCard;
        product.GiftCardType = model.Product.GiftCardType;
        product.Weight = model.Product.Weight is > 0 ? model.Product.Weight : null;
        product.StockTrackingIsEnabled = model.Product.StockTrackingIsEnabled;
        // Same rule as on create: a product with variations is a "parent" (not sold itself). Without this,
        // a product that gets variants after it was created stays a simple product for the storefront.
        product.HasOptions = model.Product.Variations.Any();
        product.LatestUpdatedBy = currentUser;
        product.LatestUpdatedOn = DateTimeOffset.UtcNow;

        if (isPriceChanged)
        {
            product.PriceHistories.Add(CreatePriceHistory(currentUser, product));
        }

        await SaveProductMedias(model, product);

        foreach (var productMediaId in model.Product.DeletedMediaIds)
        {
            var productMedia = product.Medias.First(x => x.Id == productMediaId);
            _productMediaRepository.Remove(productMedia);
            await _mediaService.DeleteMediaAsync(productMedia.Media);
        }

        AddOrDeleteProductOption(model, product);
        AddOrDeleteProductAttribute(model, product);
        AddOrDeleteCategories(model, product);
        await AddOrDeleteProductVariation(currentUser, model, product);
        AddOrDeleteProductLinks(model, product);
        // Variants are sold as their parent: a gift card product's variants are gift cards of the same type, and they weigh the same.
        foreach (var variation in product.ProductLinks.Where(x => x.LinkType == ProductLinkType.Super).Select(x => x.LinkedProduct))
        {
            variation.IsGiftCard = product.IsGiftCard;
            variation.GiftCardType = product.GiftCardType;
            variation.Weight = product.Weight;
            variation.VendorId = product.VendorId;
        }

        await _productService.Update(product);
        return Result.Ok();
    }

    public async Task<Result> TogglePublished(long id)
    {
        var product = await _productRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        var access = await CheckAccess(product);
        if (!access.Success)
        {
            return access;
        }

        product.IsPublished = !product.IsPublished;
        await _productRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> Delete(long id)
    {
        var product = await _productRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        var access = await CheckAccess(product);
        if (!access.Success)
        {
            return access;
        }

        await _productService.Delete(product);
        return Result.Ok();
    }

    public Task<ProductCloneFormVm> GetCloneForm(long id) =>
        _productRepository.Query().Where(x => x.Id == id).Select(x => new ProductCloneFormVm { Id = x.Id, Name = x.Name }).FirstOrDefaultAsync();

    public async Task<Result<long>> Clone(ProductCloneFormVm model)
    {
        var product = await _productRepository.Query()
            .Include(x => x.AttributeValues)
            .Include(x => x.Categories)
            .FirstOrDefaultAsync(x => x.Id == model.Id);
        var access = await CheckAccess(product);
        if (!access.Success)
        {
            return Result.Fail<long>(access.Error);
        }

        var currentUser = await _backOffice.GetUser();
        var newProduct = product.Clone();
        newProduct.Name = model.Name;
        newProduct.Slug = model.Slug;
        newProduct.CreatedById = currentUser.Id;
        newProduct.LatestUpdatedById = currentUser.Id;
        newProduct.CreatedOn = DateTimeOffset.UtcNow;
        newProduct.LatestUpdatedOn = DateTimeOffset.UtcNow;
        newProduct.PriceHistories.Add(CreatePriceHistory(currentUser, newProduct));

        await _productService.Create(newProduct);
        return Result.Ok(newProduct.Id);
    }

    public async Task<ProductTranslationForm> GetTranslation(long id, string culture)
    {
        var product = await _productRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (product == null)
        {
            return null;
        }

        var translated = await _translations.Get(nameof(Product), id, culture);
        return new ProductTranslationForm
        {
            DefaultCultureName = product.Name,
            Name = translated.Or(nameof(Product.Name), null),
            ShortDescription = translated.Or(nameof(Product.ShortDescription), null),
            Description = translated.Or(nameof(Product.Description), null),
            Specification = translated.Or(nameof(Product.Specification), null)
        };
    }

    public async Task<Result> SaveTranslation(long id, string culture, ProductTranslationForm model)
    {
        if (!await _productRepository.Query().AnyAsync(x => x.Id == id))
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        await _translations.Save(nameof(Product), id, culture, new Dictionary<string, string>
        {
            [nameof(Product.Name)] = model.Name,
            [nameof(Product.ShortDescription)] = HtmlContent.Sanitize(model.ShortDescription),
            [nameof(Product.Description)] = HtmlContent.Sanitize(model.Description),
            [nameof(Product.Specification)] = HtmlContent.Sanitize(model.Specification)
        });
        return Result.Ok();
    }

    private static Task<Result> CheckAccess(Product product) =>
        Task.FromResult(product == null ? Result.Fail(ResultErrors.NotFound) : Result.Ok());

    private async Task<IQueryable<Product>> ApplyFilter(IQueryable<Product> query, ProductGridFilter filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Name))
        {
            query = query.WhereContainsText(x => x.Name, filter.Name);
        }

        if (filter.HasOptions.HasValue)
        {
            query = query.Where(x => x.HasOptions == filter.HasOptions.Value);
        }

        if (filter.IsVisibleIndividually.HasValue)
        {
            query = query.Where(x => x.IsVisibleIndividually == filter.IsVisibleIndividually.Value);
        }

        if (filter.IsPublished.HasValue)
        {
            query = query.Where(x => x.IsPublished == filter.IsPublished.Value);
        }

        if (filter.Status.Count > 0)
        {
            var published = filter.Status.Contains("published");
            var hidden = filter.Status.Contains("hidden");
            var stopped = filter.Status.Contains("stopped");
            query = query.Where(x => (published && x.IsPublished && x.IsAllowToOrder) || (hidden && !x.IsPublished) || (stopped && x.IsPublished && !x.IsAllowToOrder));
        }

        if (filter.CategoryIds.Count > 0)
        {
            var categoryIds = await WithSubcategories(filter.CategoryIds);
            query = query.Where(x => x.Categories.Any(c => categoryIds.Contains(c.CategoryId)));
        }

        if (filter.BrandIds.Count > 0)
        {
            query = query.Where(x => x.BrandId.HasValue && filter.BrandIds.Contains(x.BrandId.Value));
        }

        if (filter.Stock.Count > 0)
        {
            var inStock = filter.Stock.Contains("in");
            var outOfStock = filter.Stock.Contains("out");
            var untracked = filter.Stock.Contains("untracked");
            // A product with variants is in stock when any of its variants is.
            query = query.Where(x =>
                (untracked && !x.StockTrackingIsEnabled) ||
                (x.StockTrackingIsEnabled && (
                    (inStock && (x.ProductLinks.Any(l => l.LinkType == ProductLinkType.Super && !l.LinkedProduct.IsDeleted)
                        ? x.ProductLinks.Any(l => l.LinkType == ProductLinkType.Super && !l.LinkedProduct.IsDeleted && l.LinkedProduct.StockQuantity > 0)
                        : x.StockQuantity > 0)) ||
                    (outOfStock && !(x.ProductLinks.Any(l => l.LinkType == ProductLinkType.Super && !l.LinkedProduct.IsDeleted)
                        ? x.ProductLinks.Any(l => l.LinkType == ProductLinkType.Super && !l.LinkedProduct.IsDeleted && l.LinkedProduct.StockQuantity > 0)
                        : x.StockQuantity > 0)))));
        }

        if (filter.Kind.Count > 0)
        {
            var variants = filter.Kind.Contains("variants");
            var simple = filter.Kind.Contains("simple");
            var featured = filter.Kind.Contains("featured");
            var callForPricing = filter.Kind.Contains("call-for-pricing");
            query = query.Where(x =>
                (variants && x.ProductLinks.Any(l => l.LinkType == ProductLinkType.Super && !l.LinkedProduct.IsDeleted)) ||
                (simple && !x.ProductLinks.Any(l => l.LinkType == ProductLinkType.Super && !l.LinkedProduct.IsDeleted)) ||
                (featured && x.IsFeatured) ||
                (callForPricing && x.IsCallForPricing));
        }

        query = query.WhereInNumberRange(x => x.Price, filter.Price);
        query = query.WhereInDateRange(x => x.CreatedOn, filter.Created);
        query = query.WhereInDateRange(x => x.LatestUpdatedOn, filter.Updated);
        return query;
    }

    /// <summary>The given categories plus every category below them.</summary>
    private async Task<List<long>> WithSubcategories(IEnumerable<long> ids)
    {
        var all = await _categoryRepository.Query().Where(x => !x.IsDeleted).Select(x => new { x.Id, x.ParentId }).ToListAsync();
        var result = new HashSet<long>(ids);
        var queue = new Queue<long>(result);
        while (queue.Count > 0)
        {
            var parent = queue.Dequeue();
            foreach (var child in all.Where(x => x.ParentId == parent && result.Add(x.Id)))
            {
                queue.Enqueue(child.Id);
            }
        }

        return [.. result];
    }

    private IEnumerable<string> GetProductImageUrls(long productId)
    {
        var imageUrls = _productMediaRepository.Query()
            .Where(x => x.ProductId == productId)
            .OrderByDescending(x => x.Id)
            .Select(x => x.Media)
            .ToList()
            .Select(x => _mediaService.GetMediaUrl(x));

        return imageUrls;
    }

    private async Task MapProductVariationVmToProduct(User loginUser, ProductForm model, Product product)
    {
        foreach (var variationVm in model.Product.Variations)
        {
            var productLink = new ProductLink
            {
                LinkType = ProductLinkType.Super,
                Product = product,
                LinkedProduct = product.Clone()
            };

            productLink.LinkedProduct.CreatedById = loginUser.Id;
            productLink.LinkedProduct.LatestUpdatedById = loginUser.Id;
            productLink.LinkedProduct.Name = variationVm.Name;
            productLink.LinkedProduct.Slug = variationVm.Name.ToUrlFriendly();
            productLink.LinkedProduct.Sku = variationVm.Sku;
            productLink.LinkedProduct.Gtin = variationVm.Gtin;
            productLink.LinkedProduct.Price = variationVm.Price;
            productLink.LinkedProduct.OldPrice = variationVm.OldPrice;
            productLink.LinkedProduct.NormalizedName = variationVm.NormalizedName;
            productLink.LinkedProduct.HasOptions = false;
            productLink.LinkedProduct.IsVisibleIndividually = false;

            if(product.ThumbnailImage != null)
            {
                productLink.LinkedProduct.ThumbnailImage = new Media { FileName = product.ThumbnailImage.FileName };
            }

            await MapProductVariantImageFromVm(variationVm, productLink.LinkedProduct);

            foreach (var combinationVm in variationVm.OptionCombinations)
            {
                productLink.LinkedProduct.AddOptionCombination(new ProductOptionCombination
                {
                    OptionId = combinationVm.OptionId,
                    Value = combinationVm.Value,
                    SortIndex = combinationVm.SortIndex
                });
            }

            var productPriceHistory = CreatePriceHistory(loginUser, productLink.LinkedProduct);
            product.PriceHistories.Add(productPriceHistory);

            product.AddProductLinks(productLink);
        }
    }

    private async Task MapProductVariantImageFromVm(ProductVariationVm variationVm, Product product)
    {
        if (variationVm.ThumbnailImage != null)
        {
            var thumbnailImageFileName = await _mediaUpload.Save(variationVm.ThumbnailImage);
            if (product.ThumbnailImage != null)
            {
                product.ThumbnailImage.FileName = thumbnailImageFileName;
            }
            else
            {
                product.ThumbnailImage = new Media { FileName = thumbnailImageFileName };
            }
        }

        foreach (var image in variationVm.NewImages)
        {
            var fileName = await _mediaUpload.Save(image);
            var productMedia = new ProductMedia
            {
                Product = product,
                Media = new Media { FileName = fileName, MediaType = MediaType.Image }
            };

            product.AddMedia(productMedia);
        }
    }

    private static ProductPriceHistory CreatePriceHistory(User loginUser, Product product)
    {
        return new ProductPriceHistory
        {
            CreatedBy = loginUser,
            Product = product,
            Price = product.Price,
            OldPrice = product.OldPrice,
            SpecialPrice = product.SpecialPrice,
            SpecialPriceStart = product.SpecialPriceStart,
            SpecialPriceEnd = product.SpecialPriceEnd
        };
    }

    private ProductLinkItemVm ToLinkItem(Product linked) => new()
    {
        Id = linked.Id,
        Name = linked.Name,
        IsPublished = linked.IsPublished,
        Sku = linked.Sku,
        Price = linked.Price,
        ThumbnailImageUrl = linked.ThumbnailImage == null ? null : _mediaService.GetThumbnailUrl(linked.ThumbnailImage)
    };

    private static void MapProductLinkVmToProduct(ProductForm model, Product product)
    {
        foreach (var relatedProductVm in model.Product.RelatedProducts)
        {
            var productLink = new ProductLink
            {
                LinkType = ProductLinkType.Related,
                Product = product,
                LinkedProductId = relatedProductVm.Id
            };

            product.AddProductLinks(productLink);
        }

        foreach (var crossSellProductVm in model.Product.CrossSellProducts)
        {
            var productLink = new ProductLink
            {
                LinkType = ProductLinkType.CrossSell,
                Product = product,
                LinkedProductId = crossSellProductVm.Id
            };

            product.AddProductLinks(productLink);
        }
    }

    private void AddOrDeleteCategories(ProductForm model, Product product)
    {
        foreach (var categoryId in model.Product.CategoryIds)
        {
            if (product.Categories.Any(x => x.CategoryId == categoryId))
            {
                continue;
            }

            var productCategory = new ProductCategory
            {
                CategoryId = categoryId
            };
            product.AddCategory(productCategory);
        }

        var deletedProductCategories =
            product.Categories.Where(productCategory => !model.Product.CategoryIds.Contains(productCategory.CategoryId))
                .ToList();

        foreach (var deletedProductCategory in deletedProductCategories)
        {
            deletedProductCategory.Product = null;
            product.Categories.Remove(deletedProductCategory);
            _productCategoryRepository.Remove(deletedProductCategory);
        }
    }

    private void AddOrDeleteProductOption(ProductForm model, Product product)
    {
        var optionIndex = 0;
        foreach (var optionVm in model.Product.Options)
        {
            var optionValue = product.OptionValues.FirstOrDefault(x => x.OptionId == optionVm.Id);
            if (optionValue == null)
            {
                product.AddOptionValue(new ProductOptionValue
                {
                    OptionId = optionVm.Id,
                    DisplayType = optionVm.DisplayType,
                    Value = VibeJson.Serialize(optionVm.Values),
                    SortIndex = optionIndex
                });
            }
            else
            {
                optionValue.Value = VibeJson.Serialize(optionVm.Values);
                optionValue.DisplayType = optionVm.DisplayType;
                optionValue.SortIndex = optionIndex;
            }

            optionIndex++;
        }

        var deletedProductOptionValues = product.OptionValues.Where(x => model.Product.Options.All(vm => vm.Id != x.OptionId)).ToList();

        foreach (var productOptionValue in deletedProductOptionValues)
        {
            product.OptionValues.Remove(productOptionValue);
            _productOptionValueRepository.Remove(productOptionValue);
        }
    }

    private async Task AddOrDeleteProductVariation(User loginUser,  ProductForm model, Product product)
    {
        foreach (var productVariationVm in model.Product.Variations)
        {
            var productLink = product.ProductLinks.Where(x => x.LinkType == ProductLinkType.Super).FirstOrDefault(x => x.LinkedProduct.Name == productVariationVm.Name);
            if (productLink == null)
            {
                productLink = new ProductLink
                {
                    LinkType = ProductLinkType.Super,
                    Product = product,
                    LinkedProduct = product.Clone()
                };

                productLink.LinkedProduct.CreatedById = loginUser.Id;
                productLink.LinkedProduct.LatestUpdatedById = loginUser.Id;
                productLink.LinkedProduct.Name = productVariationVm.Name;
                productLink.LinkedProduct.Slug = StringHelper.ToUrlFriendly(productVariationVm.Name);
                productLink.LinkedProduct.Sku = productVariationVm.Sku;
                productLink.LinkedProduct.Gtin = productVariationVm.Gtin;
                productLink.LinkedProduct.Price = productVariationVm.Price;
                productLink.LinkedProduct.OldPrice = productVariationVm.OldPrice;
                productLink.LinkedProduct.NormalizedName = productVariationVm.NormalizedName;
                productLink.LinkedProduct.HasOptions = false;
                productLink.LinkedProduct.IsVisibleIndividually = false;
                // Clone() copies the parent's StockQuantity; a new variant has no stock until it is received into a warehouse.
                productLink.LinkedProduct.StockQuantity = 0;
                if(product.ThumbnailImage != null)
                {
                    productLink.LinkedProduct.ThumbnailImage = new Media { FileName = product.ThumbnailImage.FileName };
                }

                await MapProductVariantImageFromVm(productVariationVm, productLink.LinkedProduct);

                foreach (var combinationVm in productVariationVm.OptionCombinations)
                {
                    productLink.LinkedProduct.AddOptionCombination(new ProductOptionCombination
                    {
                        OptionId = combinationVm.OptionId,
                        Value = combinationVm.Value,
                        SortIndex = combinationVm.SortIndex
                    });
                }

                var productPriceHistory = CreatePriceHistory(loginUser, productLink.LinkedProduct);
                productLink.LinkedProduct.PriceHistories.Add(productPriceHistory);

                product.AddProductLinks(productLink);
            }
            else
            {
                var isPriceChanged = false;
                if(productLink.LinkedProduct.Price != productVariationVm.Price ||
                    productLink.LinkedProduct.OldPrice != productVariationVm.OldPrice)
                {
                    isPriceChanged = true;
                }

                productLink.LinkedProduct.LatestUpdatedById = loginUser.Id;
                productLink.LinkedProduct.LatestUpdatedOn = DateTimeOffset.UtcNow;
                productLink.LinkedProduct.Sku = productVariationVm.Sku;
                productLink.LinkedProduct.Gtin = productVariationVm.Gtin;
                productLink.LinkedProduct.Price = productVariationVm.Price;
                productLink.LinkedProduct.OldPrice = productVariationVm.OldPrice;
                productLink.LinkedProduct.IsDeleted = false;
                productLink.LinkedProduct.StockTrackingIsEnabled = product.StockTrackingIsEnabled;

                await MapProductVariantImageFromVm(productVariationVm, productLink.LinkedProduct);

                if (isPriceChanged)
                {
                    var productPriceHistory = CreatePriceHistory(loginUser, productLink.LinkedProduct);
                    productLink.LinkedProduct.PriceHistories.Add(productPriceHistory);
                }
            }
        }

        foreach (var productLink in product.ProductLinks.Where(x => x.LinkType == ProductLinkType.Super).ToList())
        {
            if (model.Product.Variations.All(x => x.Name != productLink.LinkedProduct.Name))
            {
                _productLinkRepository.Remove(productLink);
                productLink.LinkedProduct.IsDeleted = true;
            }
        }
    }

    // Due to some issue with EF Core, we have to use _productLinkRepository in this case.
    private void AddOrDeleteProductLinks(ProductForm model, Product product)
    {
        foreach (var relatedProductVm in model.Product.RelatedProducts)
        {
            var productLink = product.ProductLinks.Where(x => x.LinkType == ProductLinkType.Related).FirstOrDefault(x => x.LinkedProductId == relatedProductVm.Id);
            if (productLink == null)
            {
                productLink = new ProductLink
                {
                    LinkType = ProductLinkType.Related,
                    Product = product,
                    LinkedProductId = relatedProductVm.Id,
                };

                _productLinkRepository.Add(productLink);
            }
        }

        foreach (var productLink in product.ProductLinks.Where(x => x.LinkType == ProductLinkType.Related).ToList())
        {
            if (model.Product.RelatedProducts.All(x => x.Id != productLink.LinkedProductId))
            {
                _productLinkRepository.Remove(productLink);
            }
        }

        foreach (var crossSellProductVm in model.Product.CrossSellProducts)
        {
            var productLink = product.ProductLinks.Where(x => x.LinkType == ProductLinkType.CrossSell).FirstOrDefault(x => x.LinkedProductId == crossSellProductVm.Id);
            if (productLink == null)
            {
                productLink = new ProductLink
                {
                    LinkType = ProductLinkType.CrossSell,
                    Product = product,
                    LinkedProductId = crossSellProductVm.Id,
                };

                _productLinkRepository.Add(productLink);
            }
        }

        foreach (var productLink in product.ProductLinks.Where(x => x.LinkType == ProductLinkType.CrossSell).ToList())
        {
            if (model.Product.CrossSellProducts.All(x => x.Id != productLink.LinkedProductId))
            {
                _productLinkRepository.Remove(productLink);
            }
        }
    }

    private void AddOrDeleteProductAttribute(ProductForm model, Product product)
    {
        foreach (var productAttributeVm in model.Product.Attributes)
        {
            var productAttrValue =
                product.AttributeValues.FirstOrDefault(x => x.AttributeId == productAttributeVm.Id);
            if (productAttrValue == null)
            {
                productAttrValue = new ProductAttributeValue
                {
                    AttributeId = productAttributeVm.Id,
                    Value = productAttributeVm.Value
                };
                product.AddAttributeValue(productAttrValue);
            }
            else
            {
                productAttrValue.Value = productAttributeVm.Value;
            }
        }

        var deletedAttrValues =
            product.AttributeValues.Where(attrValue => model.Product.Attributes.All(x => x.Id != attrValue.AttributeId))
                .ToList();

        foreach (var deletedAttrValue in deletedAttrValues)
        {
            deletedAttrValue.Product = null;
            product.AttributeValues.Remove(deletedAttrValue);
            _productAttributeValueRepository.Remove(deletedAttrValue);
        }
    }

    private async Task SaveProductMedias(ProductForm model, Product product)
    {
        if (model.ThumbnailImage != null)
        {
            var fileName = await _mediaUpload.Save(model.ThumbnailImage);
            if (product.ThumbnailImage != null)
            {
                product.ThumbnailImage.FileName = fileName;
            }
            else
            {
                product.ThumbnailImage = new Media {FileName = fileName};
            }
        }

        foreach (var file in model.ProductImages)
        {
            var fileName = await _mediaUpload.Save(file);
            var productMedia = new ProductMedia
            {
                Product = product,
                Media = new Media {FileName = fileName, MediaType = MediaType.Image}
            };
            product.AddMedia(productMedia);
        }

        foreach (var file in model.ProductDocuments)
        {
            var fileName = await _mediaUpload.Save(file);
            var productMedia = new ProductMedia
            {
                Product = product,
                Media = new Media { FileName = fileName, MediaType = MediaType.File, Caption = file.FileName }
            };
            product.AddMedia(productMedia);
        }
    }
}

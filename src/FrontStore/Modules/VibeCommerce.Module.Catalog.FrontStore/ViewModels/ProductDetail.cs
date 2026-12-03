using System.Collections.Generic;
using System.Linq;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStore.ViewModels;

public class ProductDetail
{
    public long Id { get; set; }

    public string Name { get; set; }

    public string Slug { get; set; }

    public string ShortDescription { get; set; }

    public string MetaTitle { get; set; }

    public string MetaKeywords { get; set; }

    public string MetaDescription { get; set; }

    public CalculatedProductPrice CalculatedProductPrice { get; set; }

    public string Description { get; set; }

    public string Specification { get; set; }

    public bool IsCallForPricing { get; set; }

    public bool IsAllowToOrder { get; set; }

    public bool StockTrackingIsEnabled { get; set; }

    public int StockQuantity { get; set; }

    public int ReviewsCount { get; set; }

    public double? RatingAverage { get; set; }

    public bool HasVariation => Variations.Any();

    public IList<ProductDetailOption> AvailableOptions
    {
        get
        {
            var options = from opt in Variations.SelectMany(x => x.Options)
                          group opt by new
                          {
                              opt.OptionId,
                              opt.OptionName
                          }
                into g
                          select new ProductDetailOption
                          {
                              OptionId = g.Key.OptionId,
                              OptionName = g.Key.OptionName,
                              Values = [.. g.Select(x => x.Value).Distinct()]
                          };

            return [.. options];
        }
    }

    public IDictionary<string, ProductOptionDisplay> OptionDisplayValues { get; set; } = new Dictionary<string, ProductOptionDisplay>();

    public IList<MediaViewModel> Images { get; set; } = [];

    public IList<ProductDetailVariation> Variations { get; set; } = [];

    public IList<ProductDetailAttribute> Attributes { get; set; } = [];

    public IList<ProductDetailCategory> Categories { get; set; } = [];

    public IList<ProductThumbnail> RelatedProducts { get; set; } = [];

    public IList<ProductThumbnail> CrossSellProducts { get; set; } = [];

    public Brand Brand { get; set; }
}

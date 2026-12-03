using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Module.Catalog.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStoreWeb.ViewModels;

public class SearchOption
{
    public string Query { get; set; }

    public string Brand { get; set; }

    public string Category { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }

    public string Sort { get; set; }

    public int? MinPrice { get; set; }

    public int? MaxPrice { get; set; }

    public Dictionary<string, string> ToDictionary()
    {
        var dict = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(Query))
        {
            dict.Add("query", Query);
        }

        if (!string.IsNullOrWhiteSpace(Brand))
        {
            dict.Add("brand", Brand);
        }

        if (!string.IsNullOrWhiteSpace(Category))
        {
            dict.Add("category", Category);
        }

        if (MinPrice.HasValue)
        {
            dict.Add("minPrice", MinPrice.Value.ToString());
        }

        if (MaxPrice.HasValue)
        {
            dict.Add("maxPrice", MaxPrice.Value.ToString());
        }

        if (!string.IsNullOrWhiteSpace(Sort))
        {
            dict.Add("sort", Sort);
        }

        return dict;
    }

    public IList<string> GetBrands()
    {
        return string.IsNullOrWhiteSpace(Brand) ? [] : Brand.Split(["--"], StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    public IList<string> GetCategories()
    {
        return string.IsNullOrWhiteSpace(Category) ? [] : Category.Split(["--"], StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    public string ToJson()
    {
        // Embedded in the page's script: camelCase, HTML-safe escaping.
        return JsonSerializer.Serialize(this, VibeJson.Web);
    }
}

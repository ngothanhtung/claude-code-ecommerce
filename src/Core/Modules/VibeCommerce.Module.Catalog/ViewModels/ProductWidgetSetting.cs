using System.Text.Json.Serialization;

namespace VibeCommerce.Module.Catalog.ViewModels;

public class ProductWidgetSetting
{
    public int NumberOfProducts { get; set; }

    public long? CategoryId { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ProductWidgetOrderBy OrderBy { get; set; }

    public bool FeaturedOnly { get; set; }
}

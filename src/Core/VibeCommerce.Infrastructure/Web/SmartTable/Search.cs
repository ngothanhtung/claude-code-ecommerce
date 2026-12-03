using System.Text.Json.Nodes;

namespace VibeCommerce.Infrastructure.Web.SmartTable;

public class Search
{
    /// <summary>The grid's filter values; read them with <see cref="GridFilter.ReadFilter{T}"/> into a typed class.</summary>
    public JsonObject PredicateObject { get; set; }
}

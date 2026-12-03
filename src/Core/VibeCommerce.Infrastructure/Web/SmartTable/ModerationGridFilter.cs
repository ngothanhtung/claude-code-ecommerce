using System.Collections.Generic;

namespace VibeCommerce.Infrastructure.Web.SmartTable;

/// <summary>Search object of the moderation grids (reviews, review replies, product questions).</summary>
public class ModerationGridFilter
{
    public long? Id { get; set; }

    /// <summary>Exact product name (links from a product).</summary>
    public string EntityName { get; set; }

    /// <summary>One status (legacy single-value filter).</summary>
    public int? Status { get; set; }

    /// <summary>Any of these statuses (filter chip).</summary>
    public List<int> Statuses { get; set; } = [];

    /// <summary>Any of these star ratings (reviews only).</summary>
    public List<int> Ratings { get; set; } = [];

    /// <summary>Store-local day range: "today", "7d", "30d", "90d", "12m" or "yyyy-MM-dd..yyyy-MM-dd".</summary>
    public string Created { get; set; }

    /// <summary>Author or product name (the list's search box).</summary>
    public string Search { get; set; }
}

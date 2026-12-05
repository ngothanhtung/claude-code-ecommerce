using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Cms.Models;

public class Page : Content
{
    public string Body { get; set; }

    /// <summary>Storefront category (breadcrumb, category listing); deleting the category keeps the page.</summary>
    public long? PageCategoryId { get; set; }

    public PageCategory PageCategory { get; set; }

    /// <summary>Back-office group; deleting the group keeps the page.</summary>
    public long? PageGroupId { get; set; }

    public PageGroup PageGroup { get; set; }

    /// <summary>Order inside its category (smaller first).</summary>
    public int DisplayOrder { get; set; }
}

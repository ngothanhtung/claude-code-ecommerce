using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;

namespace VibeCommerce.Module.Inventory.Models;

/// <summary>
/// A combo (kit) product is made of components: it has no stock of its own, selling it takes the components out of
/// stock (automatic deduction), and the quantity it can be sold in follows the scarcest component.
/// </summary>
public class ProductComponent : EntityBase
{
    public long ProductId { get; set; }

    public Product Product { get; set; }

    public long ComponentId { get; set; }

    public Product Component { get; set; }

    /// <summary>Units of the component in one combo.</summary>
    public int Quantity { get; set; } = 1;
}

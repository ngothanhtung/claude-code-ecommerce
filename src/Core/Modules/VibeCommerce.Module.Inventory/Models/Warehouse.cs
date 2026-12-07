using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Inventory.Models;

public class Warehouse : EntityBase
{
    public Warehouse() { }

    public Warehouse(long id)
    {
        Id = id;
    }

    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(450)]
    public string Name { get; set; }

    /// <summary>Short code printed on stock documents (optional).</summary>
    [StringLength(50)]
    public string Code { get; set; }

    /// <summary>Order of the warehouses when stock is reserved for an order: the first one that has enough wins.</summary>
    public int Priority { get; set; }

    /// <summary>Inactive warehouses keep their stock and history but are not sold from and not counted as available.</summary>
    public bool IsActive { get; set; } = true;

    public long AddressId { get; set; }

    /// <summary>Pickup point pinned on the map (shipment tracking, carriers that need coordinates such as Grab).</summary>
    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    public long? VendorId { get; set; }

    public Vendor Vendor { get; set; }

    public Address Address { get; set; }
}

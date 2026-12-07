using System.ComponentModel.DataAnnotations;

namespace VibeCommerce.Module.Inventory.BackOffice.ViewModels;

public class WarehouseVm
{
    public long Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string Name { get; set; }

    public string Code { get; set; }

    /// <summary>Lower first when stock is reserved for orders.</summary>
    public int Priority { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Pinned on the map: where couriers pick up (needed by GrabExpress).</summary>
    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    /// <summary>The seller (vendor) the warehouse belongs to; null = the store's own warehouse.</summary>
    public long? VendorId { get; set; }

    public long AddressId { get; set; }

    public string ContactName { get; set; } 

    public string Phone { get; set; }

    public string AddressLine1 { get; set; }

    public string AddressLine2 { get; set; }

    public string City { get; set; }

    public string ZipCode { get; set; }

    public long? DistrictId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "State or Province is required")]
    public long StateOrProvinceId { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string CountryId { get; set; }
}

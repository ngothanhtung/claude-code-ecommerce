using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Shipping.Models;

public class ShippingProvider : EntityBaseWithTypedId<string>
{
    public ShippingProvider()
    {

    }

    public ShippingProvider(string id)
    {
        Id = id;
    }

    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(450)]
    public string Name { get; set; }

    public bool IsEnabled { get; set; }

    [StringLength(450)]
    public string ConfigureUrl { get; set; }

    public bool ToAllShippingEnabledCountries { get; set; }

    [StringLength(1000)]
    public string OnlyCountryIdsString { get; set; }

    public IList<string> OnlyCountryIds
    {
        get
        {
            if (string.IsNullOrWhiteSpace(OnlyCountryIdsString))
            {
                return [];
            }

            return [.. OnlyCountryIdsString.Split(',')];
        }
    }

    public bool ToAllShippingEnabledStatesOrProvinces { get; set; }

    [StringLength(1000)]
    public string OnlyStateOrProvinceIdsString { get; set; }

    public IList<long> OnlyStateOrProvinceIds
    {
        get
        {
            if (string.IsNullOrWhiteSpace(OnlyStateOrProvinceIdsString))
            {
                return [];
            }

            return [.. OnlyStateOrProvinceIdsString.Split(',').Select(long.Parse)];
        }
    }

    /// <summary>
    /// Additional setting for specific provider. Stored as json string.
    /// </summary>
    public string AdditionalSettings { get; set; }

    [StringLength(450)]
    public string ShippingPriceServiceTypeName { get; set; }
}

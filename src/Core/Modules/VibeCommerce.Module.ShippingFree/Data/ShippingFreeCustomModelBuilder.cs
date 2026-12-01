using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Shipping.Models;

namespace VibeCommerce.Module.ShippingFree.Data
{
    public class ShippingFreeCustomModelBuilder : ICustomModelBuilder
    {
        public void Build(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ShippingProvider>().HasData(new ShippingProvider("FreeShip") { Name = "Free Ship", IsEnabled = true, ConfigureUrl = "", ShippingPriceServiceTypeName = "VibeCommerce.Module.ShippingFree.Services.FreeShippingServiceProvider,VibeCommerce.Module.ShippingFree", AdditionalSettings = "{MinimumOrderAmount : 1}", ToAllShippingEnabledCountries = true, ToAllShippingEnabledStatesOrProvinces = true });
        }
    }
}

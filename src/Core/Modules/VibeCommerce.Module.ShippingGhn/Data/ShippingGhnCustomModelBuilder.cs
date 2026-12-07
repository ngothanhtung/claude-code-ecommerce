using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Shipping.Models;

namespace VibeCommerce.Module.ShippingGhn.Data;

public class ShippingGhnCustomModelBuilder : ICustomModelBuilder
{
    public void Build(ModelBuilder modelBuilder)
    {
        // Off until the shop enters its GHN token (back office "Vận chuyển > Giao Hàng Nhanh").
        modelBuilder.Entity<ShippingProvider>().HasData(new ShippingProvider("GHN")
        {
            Name = "Giao Hàng Nhanh (GHN)",
            IsEnabled = false,
            ConfigureUrl = "",
            ShippingPriceServiceTypeName = "VibeCommerce.Module.ShippingGhn.Services.GhnShippingPriceProvider,VibeCommerce.Module.ShippingGhn",
            AdditionalSettings = "{\"IsSandbox\":true,\"RequiredNote\":\"CHOXEMHANGKHONGTHU\",\"PaymentTypeId\":1,\"DeclareValue\":true,\"CheckoutName\":\"Giao Hàng Nhanh (GHN)\"}",
            ToAllShippingEnabledCountries = true,
            ToAllShippingEnabledStatesOrProvinces = true
        });
    }
}

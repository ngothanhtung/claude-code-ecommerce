using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Shipping.Models;

namespace VibeCommerce.Module.ShippingGrab.Data;

public class ShippingGrabCustomModelBuilder : ICustomModelBuilder
{
    public void Build(ModelBuilder modelBuilder)
    {
        // Off until the shop enters its GrabExpress API client (back office "Vận chuyển > GrabExpress").
        modelBuilder.Entity<ShippingProvider>().HasData(new ShippingProvider("GrabExpress")
        {
            Name = "GrabExpress",
            IsEnabled = false,
            ConfigureUrl = "",
            ShippingPriceServiceTypeName = "VibeCommerce.Module.ShippingGrab.Services.GrabShippingPriceProvider,VibeCommerce.Module.ShippingGrab",
            AdditionalSettings = "{\"IsSandbox\":true,\"ServiceType\":\"INSTANT\",\"VehicleType\":\"BIKE\",\"PaymentMethod\":\"CASHLESS\",\"CheckoutName\":\"Giao nhanh nội thành (Grab)\"}",
            ToAllShippingEnabledCountries = true,
            ToAllShippingEnabledStatesOrProvinces = true
        });
    }
}

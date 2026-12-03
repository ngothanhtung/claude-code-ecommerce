using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Payments.Models;

namespace VibeCommerce.Module.PaymentMomo.Data;

public class PaymentMomoCustomModelBuilder : ICustomModelBuilder
{
    public void Build(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PaymentProvider>().HasData(
            new PaymentProvider("MomoPayment") { Name = "Momo Payment", LandingViewComponentName = "MomoLanding", ConfigureUrl = "payments-momo-config", IsEnabled = true, AdditionalSettings = "{\"IsSandbox\":true,\"PartnerCode\":\"MOMO\",\"AccessKey\":\"F8BBA842ECF85\",\"SecretKey\":\"K951B6PE1waDMi640xX08PD3vg6EkVlz\",\"PaymentFee\":0.0}" }
        );
    }
}

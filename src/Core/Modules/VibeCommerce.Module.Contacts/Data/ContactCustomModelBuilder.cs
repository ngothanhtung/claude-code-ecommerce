using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Contacts.Data;

public class ContactCustomModelBuilder : ICustomModelBuilder
{
    public void Build(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppSetting>().HasData(
            // Contact page map: an address or "latitude,longitude" shown in an embedded Google map (no script);
            // with a Maps Embed API key in GoogleAppKey the official embed endpoint is used.
            new AppSetting("Contact.MapLocation") { Module = "Contact", IsVisibleInCommonSettingPage = true, Value = "10.8019304,106.639198" },
            new AppSetting("GoogleAppKey") { Module = "Contact", IsVisibleInCommonSettingPage = true, Value = "" }
        );
    }
}

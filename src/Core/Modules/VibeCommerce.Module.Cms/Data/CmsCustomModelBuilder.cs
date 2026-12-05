using System;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Cms.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Cms.Data;

public class CmsCustomModelBuilder : ICustomModelBuilder
{
    public void Build(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Page>(b =>
        {
            b.HasOne(x => x.PageCategory).WithMany().HasForeignKey(x => x.PageCategoryId).OnDelete(DeleteBehavior.SetNull);
            b.HasOne(x => x.PageGroup).WithMany().HasForeignKey(x => x.PageGroupId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PageCategory>()
            .HasOne(x => x.Parent).WithMany(x => x.Children).HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Menu>().HasData(
            new Menu(1) { Name = "Customer Services", IsPublished = true, IsSystem = true },
            new Menu(2) { Name = "Information", IsPublished = true, IsSystem = true }
        );

        modelBuilder.Entity<EntityType>().HasData(
            new EntityType("Page") { AreaName = "Cms", RoutingController = "Page", RoutingAction = "PageDetail", IsMenuable = true },
            new EntityType("PageCategory") { AreaName = "Cms", RoutingController = "PageCategory", RoutingAction = "PageCategoryDetail", IsMenuable = true }
        );

        modelBuilder.Entity<Widget>().HasData(
            new Widget("HtmlWidget") { Name = "Html Widget", ViewComponentName = "HtmlWidget", CreateUrl = "widget-html-create", EditUrl = "widget-html-edit", CreatedOn = new DateTimeOffset(new DateTime(2018, 5, 28, 21, 33, 39, 164, DateTimeKind.Unspecified), TimeSpan.Zero) },
            new Widget("CarouselWidget") { Name = "Carousel Widget", ViewComponentName = "CarouselWidget", CreateUrl = "widget-carousel-create", EditUrl = "widget-carousel-edit", CreatedOn = new DateTimeOffset(new DateTime(2018, 5, 28, 21, 33, 39, 164, DateTimeKind.Unspecified), TimeSpan.Zero) },
            new Widget("SpaceBarWidget") { Name = "SpaceBar Widget", ViewComponentName = "SpaceBarWidget", CreateUrl = "widget-spacebar-create", EditUrl = "widget-spacebar-edit", CreatedOn = new DateTimeOffset(new DateTime(2018, 5, 28, 21, 33, 39, 164, DateTimeKind.Unspecified), TimeSpan.Zero) },
            new Widget("HeroWidget") { Name = "Hero Widget", ViewComponentName = "HeroWidget", CreateUrl = "widget-hero-create", EditUrl = "widget-hero-edit", CreatedOn = new DateTimeOffset(new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Unspecified), TimeSpan.Zero) },
            new Widget("RichTextWidget") { Name = "Rich Text Widget", ViewComponentName = "RichTextWidget", CreateUrl = "widget-richtext-create", EditUrl = "widget-richtext-edit", CreatedOn = new DateTimeOffset(new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Unspecified), TimeSpan.Zero) }
        );
    }
}

using System;
using System.Linq;
using System.Threading.Tasks;
using Moq;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Pos.Services;
using Xunit;

namespace VibeCommerce.Module.Pos.Tests;

/// <summary>Scenarios "Tra sản phẩm theo mã" and "Dữ liệu danh mục cho máy bán hàng" of spec <c>pos-sales</c>.</summary>
public class PosCatalogServiceTests
{
    private const long Register = 1, Online = 2;

    private static readonly DateTimeOffset Eight = new(2026, 12, 18, 1, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Seven = Eight.AddHours(-1);

    private readonly TestRepository<Product> _products = new();
    private readonly TestRepository<ProductLink> _links = new();
    private readonly TestRepository<Stock> _stocks = new();
    private readonly TestRepository<ProductComponent> _components = new();
    private readonly TestRepository<StockMovement> _movements = new();

    private PosCatalogService Service()
    {
        var media = new Mock<IMediaService>();
        media.Setup(x => x.GetMediaUrl(It.IsAny<string>())).Returns<string>(name => "/user-content/" + name);
        return new(_products.Object, _links.Object, _stocks.Object, _components.Object, _movements.Object,
            new ProductPricingService(Mock.Of<ICurrencyService>()), media.Object);
    }

    private Product Product(string name, string sku = null, string gtin = null, decimal price = 100_000, Action<Product> configure = null)
    {
        var product = new Product
        {
            Name = name,
            Sku = sku,
            Gtin = gtin,
            Price = price,
            IsPublished = true,
            IsAllowToOrder = true,
            StockTrackingIsEnabled = true,
            LatestUpdatedOn = Seven
        };
        configure?.Invoke(product);
        return _products.Add(product);
    }

    private Product Variant(Product parent, string name, string sku = null, string gtin = null, Action<Product> configure = null)
    {
        parent.HasOptions = true;
        var variant = Product(name, sku, gtin, configure: x =>
        {
            x.IsVisibleIndividually = false;
            configure?.Invoke(x);
        });
        _links.Add(new ProductLink { Product = parent, ProductId = parent.Id, LinkedProduct = variant, LinkedProductId = variant.Id, LinkType = ProductLinkType.Super });
        return variant;
    }

    private void Stock(Product product, long warehouse, int quantity, int reserved = 0) =>
        _stocks.Add(new Stock { ProductId = product.Id, WarehouseId = warehouse, Quantity = quantity, ReservedQuantity = reserved });

    [Fact]
    public async Task Scanning_a_GTIN_returns_the_variant_with_its_price_and_the_registers_stock()
    {
        var shirt = Product("Áo thun", "AO-THUN");
        var medium = Variant(shirt, "Áo thun – M", "AO-THUN-M", "8934567000017", x => x.Price = 199_000);
        Stock(medium, Register, 10, reserved: 3);
        Stock(medium, Online, 50);

        var result = await Service().Lookup(" 8934567000017 ", Register);

        Assert.True(result.Success, result.Error);
        var item = result.Value.Item;
        Assert.Equal(medium.Id, item.Id);
        Assert.Equal(199_000, item.CurrentPrice);
        Assert.Equal(7, item.Available);
        Assert.Equal(shirt.Id, item.ParentId);
        Assert.Equal("Áo thun", item.ParentName);
        Assert.Empty(result.Value.Variants);
    }

    [Fact]
    public async Task A_lower_case_SKU_finds_the_product()
    {
        var product = Product("Áo thun M", "AO-THUN-M");

        var result = await Service().Lookup("ao-thun-m", Register);

        Assert.Equal(product.Id, result.Value.Item.Id);
        Assert.Equal(0, result.Value.Item.Available);
    }

    [Fact]
    public async Task A_GTIN_match_comes_before_a_SKU_match()
    {
        Product("Theo SKU", "8930000000001");
        var byGtin = Product("Theo GTIN", "KHAC", "8930000000001");

        Assert.Equal(byGtin.Id, (await Service().Lookup("8930000000001", Register)).Value.Item.Id);
    }

    [Fact]
    public async Task The_code_of_a_parent_with_variants_returns_its_sellable_variants()
    {
        var shirt = Product("Áo thun", "AO-THUN", "8934567000000");
        var small = Variant(shirt, "Áo thun – S", "AO-THUN-S");
        var medium = Variant(shirt, "Áo thun – M", "AO-THUN-M");
        Variant(shirt, "Áo thun – L (ẩn)", "AO-THUN-L", configure: x => x.IsPublished = false);

        var result = await Service().Lookup("ao-thun", Register);

        Assert.True(result.Success, result.Error);
        Assert.Null(result.Value.Item);
        Assert.Equal([small.Id, medium.Id], result.Value.Variants.Select(x => x.Id));
        Assert.Equal([small.Id, medium.Id], (await Service().Lookup("8934567000000", Register)).Value.Variants.Select(x => x.Id));
    }

    [Fact]
    public async Task Codes_of_products_that_cannot_be_sold_at_the_counter_are_not_found()
    {
        Product("Hàng người bán", "NB-1", configure: x => x.VendorId = 5);
        Product("Thẻ quà tặng", "GC-1", configure: x => x.IsGiftCard = true);
        Product("Đã ẩn", "AN-1", configure: x => x.IsPublished = false);
        Product("Đã xoá", "XOA-1", configure: x => x.IsDeleted = true);
        Product("Ngừng bán", "NGUNG-1", configure: x => x.IsAllowToOrder = false);
        var hiddenParent = Product("Cha đã ẩn", "CHA-AN", configure: x => x.IsPublished = false);
        Variant(hiddenParent, "Con của cha đã ẩn", "CON-1");

        foreach (var code in new[] { "NB-1", "GC-1", "AN-1", "XOA-1", "NGUNG-1", "CHA-AN", "CON-1", "KHONG-CO", "", null })
        {
            Assert.Equal(PosErrors.ProductNotFound, (await Service().Lookup(code, Register)).Error);
        }
    }

    [Fact]
    public async Task Syncing_changes_returns_the_repriced_product_and_the_id_of_the_hidden_one()
    {
        var repriced = Product("Sửa giá", "A");
        var hidden = Product("Bị ẩn", "B");
        var untouched = Product("Không đổi", "C");
        var soldHere = Product("Vừa bán ở quầy", "D");
        var soldOnline = Product("Vừa bán online", "E");
        Stock(soldHere, Register, 4);

        // 09:00
        repriced.Price = 150_000;
        repriced.LatestUpdatedOn = Eight.AddHours(1);
        hidden.IsPublished = false;
        hidden.LatestUpdatedOn = Eight.AddHours(1);
        _movements.Add(new StockMovement { WarehouseId = Register, ProductId = soldHere.Id, CreatedOn = Eight.AddHours(1) });
        _movements.Add(new StockMovement { WarehouseId = Online, ProductId = soldOnline.Id, CreatedOn = Eight.AddHours(1) });

        var page = await Service().GetCatalog(Register, Eight);

        Assert.Equal([repriced.Id, soldHere.Id], page.Products.Select(x => x.Id));
        Assert.Equal(150_000, page.Products[0].CurrentPrice);
        Assert.Equal(4, page.Products[1].Available);
        Assert.Equal([hidden.Id], page.RemovedIds);
        Assert.DoesNotContain(untouched.Id, page.Products.Select(x => x.Id));
        Assert.Null(page.NextAfterId);
        Assert.InRange(page.ServerTime, DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Hiding_a_parent_removes_its_variants_at_the_next_sync()
    {
        var shirt = Product("Áo thun", "AO");
        var small = Variant(shirt, "Áo thun – S", "AO-S");

        shirt.IsPublished = false;
        shirt.LatestUpdatedOn = Eight.AddHours(1);

        var page = await Service().GetCatalog(Register, Eight);

        Assert.Empty(page.Products);
        Assert.Contains(small.Id, page.RemovedIds);
    }

    [Fact]
    public async Task The_full_catalog_is_paged_by_id_and_holds_only_sellable_products()
    {
        var a = Product("A");
        var parent = Product("Cha");
        var b = Variant(parent, "B");
        Product("Người bán", configure: x => x.VendorId = 3);
        var c = Product("C");

        var first = await Service().GetCatalog(Register, null, limit: 2);
        var second = await Service().GetCatalog(Register, null, first.NextAfterId!.Value, limit: 2);

        Assert.Equal([a.Id, b.Id], first.Products.Select(x => x.Id));
        Assert.Equal([c.Id], second.Products.Select(x => x.Id));
        Assert.Null(second.NextAfterId);
        Assert.Empty(first.RemovedIds);
    }

    [Fact]
    public async Task A_combo_has_the_stock_of_its_scarcest_component_and_untracked_products_no_limit()
    {
        var cup = Product("Cốc");
        var saucer = Product("Đĩa");
        var set = Product("Bộ cốc đĩa (2 cốc + 1 đĩa)", "BO-COC");
        var service = Product("Gói quà", "GOI", configure: x => x.StockTrackingIsEnabled = false);
        Stock(cup, Register, 7);
        Stock(saucer, Register, 10);
        Stock(cup, Online, 100);
        _components.Add(new ProductComponent { ProductId = set.Id, ComponentId = cup.Id, Component = cup, Quantity = 2 });
        _components.Add(new ProductComponent { ProductId = set.Id, ComponentId = saucer.Id, Component = saucer, Quantity = 1 });

        var items = await Service().GetItems([set.Id, service.Id], Register);

        Assert.Equal(3, items.Single(x => x.Id == set.Id).Available);
        Assert.Null(items.Single(x => x.Id == service.Id).Available);
    }

    [Fact]
    public async Task The_current_price_applies_a_running_sale_price()
    {
        var product = Product("Khuyến mãi", "KM", configure: x =>
        {
            x.SpecialPrice = 80_000;
            x.SpecialPriceStart = DateTimeOffset.UtcNow.AddDays(-1);
            x.SpecialPriceEnd = DateTimeOffset.UtcNow.AddDays(1);
            x.ThumbnailImage = new Media { FileName = "km.jpg" };
        });

        var item = (await Service().Lookup("KM", Register)).Value.Item;

        Assert.Equal(80_000, item.CurrentPrice);
        Assert.Equal(100_000, item.Price);
        Assert.Equal("/user-content/km.jpg", item.ThumbnailUrl);
        Assert.Equal(product.Id, item.Id);
    }
}

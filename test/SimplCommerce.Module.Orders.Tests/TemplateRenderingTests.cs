using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Infrastructure.Templates;
using SimplCommerce.Module.Catalog.Models;
using SimplCommerce.Module.Checkouts.ViewModels;
using SimplCommerce.Module.Core.Models;
using SimplCommerce.Module.Core.Services;
using SimplCommerce.Module.Inventory.Templates;
using SimplCommerce.Module.Orders.Models;
using SimplCommerce.Module.Orders.Templates;
using SimplCommerce.Module.Orders.ViewModels;
using Xunit;

namespace SimplCommerce.Module.Orders.Tests
{
    /// <summary>Email and invoice templates are Razor components rendered without MVC (both hosts).</summary>
    public class TemplateRenderingTests
    {
        private static ITemplateRenderer CreateRenderer()
        {
            var currency = new Mock<ICurrencyService>();
            currency.Setup(x => x.FormatCurrency(It.IsAny<decimal>())).Returns<decimal>(v => v.ToString("N0", CultureInfo.InvariantCulture) + " ₫");

            var states = new Mock<IRepository<StateOrProvince>>();
            states.Setup(x => x.Query()).Returns(new[] { new StateOrProvince(1) { Name = "Hồ Chí Minh" } }.AsQueryable());
            var districts = new Mock<IRepository<District>>();
            districts.Setup(x => x.Query()).Returns(Enumerable.Empty<District>().AsQueryable());

            var localizer = new Mock<IStringLocalizer<OrderEmailToCustomer>>();
            localizer.Setup(x => x[It.IsAny<string>()]).Returns<string>(key => new LocalizedString(key, key));

            var services = new ServiceCollection()
                .AddWebEncoders(o => o.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All))
                .AddSingleton(currency.Object)
                .AddSingleton(states.Object)
                .AddSingleton(districts.Object)
                .AddSingleton(localizer.Object)
                .BuildServiceProvider();
            return new RazorComponentTemplateRenderer(services, NullLoggerFactory.Instance);
        }

        [Fact]
        public async Task Order_email_lists_items_and_totals()
        {
            var order = new Order
            {
                CreatedBy = new User { FullName = "Nguyễn Văn Khách" },
                CreatedOn = new DateTimeOffset(2026, 12, 1, 3, 0, 0, TimeSpan.Zero),
                ShippingAddress = new OrderAddress { ContactName = "Khách", AddressLine1 = "12 Lê Lợi", Phone = "0909", StateOrProvinceId = 1 },
                OrderTotal = 64000,
            };
            order.AddOrderItem(new OrderItem { Product = new Product { Name = "Cà rốt Đà Lạt" }, ProductPrice = 32000, Quantity = 2 });

            var html = await CreateRenderer().RenderAsync<OrderEmailToCustomer>(new Dictionary<string, object> { ["Order"] = order });

            Assert.Contains("Nguyễn Văn Khách", html);
            Assert.Contains("Cà rốt Đà Lạt", html);
            Assert.Contains("64,000 ₫", html);
            Assert.Contains("Hồ Chí Minh", html);
            Assert.Contains("01/12/2026 10:00", html); // UTC shown in the store time zone (Asia/Ho_Chi_Minh)
        }

        [Fact]
        public async Task Invoice_renders_a_full_html_document()
        {
            var currency = new Mock<ICurrencyService>();
            currency.Setup(x => x.FormatCurrency(It.IsAny<decimal>())).Returns<decimal>(v => v.ToString("N0", CultureInfo.InvariantCulture));
            var model = new OrderDetailVm(currency.Object)
            {
                CustomerName = "Nguyễn Văn Khách",
                CreatedOn = DateTimeOffset.UtcNow,
                ShippingAddress = new ShippingAddressVm { AddressLine1 = "12 Lê Lợi", StateOrProvinceName = "Hồ Chí Minh" },
                OrderItems = new List<OrderItemVm> { new OrderItemVm(currency.Object) { ProductName = "Cà rốt", ProductPrice = 32000, Quantity = 1 } },
            };

            var html = await CreateRenderer().RenderAsync<InvoicePdf>(new Dictionary<string, object> { ["Model"] = model });

            Assert.StartsWith("<!DOCTYPE html>", html.TrimStart());
            Assert.Contains("Nguyễn Văn Khách", html);
            Assert.Contains("Cà rốt", html);
        }

        [Fact]
        public async Task Back_in_stock_email_links_to_the_storefront()
        {
            var html = await CreateRenderer().RenderAsync<ProductBackInStockEmail>(new Dictionary<string, object>
            {
                ["Product"] = new Product { Name = "Bông cải xanh" },
                ["ProductUrl"] = "https://shop.example.vn/bong-cai-xanh",
                ["Price"] = "45.000 ₫",
            });

            Assert.Contains("https://shop.example.vn/bong-cai-xanh", html);
            Assert.Contains("45.000 ₫", html);
        }
    }
}

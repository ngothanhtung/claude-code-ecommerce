using System.Collections.Generic;
using System.Linq;
using VibeCommerce.Infrastructure.Data;
using Xunit;

namespace VibeCommerce.Infrastructure.Tests
{
    public class TextSearchTests
    {
        [Theory]
        [InlineData("Rau cải ngọt", "rau cai ngot")]
        [InlineData("Đà Lạt", "da lat")]
        [InlineData("ỔI", "oi")]
        public void Normalize_removes_case_and_diacritics(string input, string expected)
        {
            Assert.Equal(expected, TextSearch.Normalize(input));
        }

        [Fact]
        public void WhereContainsText_matches_without_accents_in_memory()
        {
            var items = new List<string> { "Rau cải ngọt", "Cà rốt Đà Lạt", "Táo" }.AsQueryable();
            Assert.Equal(new[] { "Rau cải ngọt" }, items.WhereContainsText(x => x, "RAU CAI").ToArray());
            Assert.Equal(new[] { "Cà rốt Đà Lạt" }, items.WhereContainsText(x => x, "da lat").ToArray());
            Assert.Equal(3, items.WhereContainsText(x => x, "  ").Count());
        }

        [Fact]
        public void WhereContainsTextInAny_matches_any_property()
        {
            var items = new[] { (Key: "Add to cart", Value: "Thêm vào giỏ"), (Key: "Checkout", Value: (string)null), (Key: "Search", Value: "Tìm kiếm") }.AsQueryable();
            Assert.Equal(new[] { "Add to cart" }, items.WhereContainsTextInAny("them vao", x => x.Key, x => x.Value).Select(x => x.Key).ToArray());
            Assert.Equal(new[] { "Checkout" }, items.WhereContainsTextInAny("CHECK", x => x.Key, x => x.Value).Select(x => x.Key).ToArray());
            Assert.Equal(3, items.WhereContainsTextInAny("", x => x.Key, x => x.Value).Count());
        }

        [Fact]
        public void Contains_escapes_like_wildcards()
        {
            Assert.Equal("%50\\%\\_off%", TextSearch.Contains("50%_off"));
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using SimplCommerce.Infrastructure.Data;
using Xunit;

namespace SimplCommerce.Infrastructure.Tests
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
        public void Contains_escapes_like_wildcards()
        {
            Assert.Equal("%50\\%\\_off%", TextSearch.Contains("50%_off"));
        }
    }
}

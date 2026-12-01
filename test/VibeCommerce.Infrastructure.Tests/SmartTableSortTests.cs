using System.Linq;
using VibeCommerce.Infrastructure.Web.SmartTable;
using Xunit;

namespace VibeCommerce.Infrastructure.Tests
{
    public class SmartTableSortTests
    {
        private sealed class Customer
        {
            public string FullName { get; set; }
        }

        private sealed class Row
        {
            public long Id { get; set; }
            public string Name { get; set; }
            public bool IsActive { get; set; }
            public Customer Customer { get; set; }
        }

        private static readonly Row[] Rows =
        [
            new Row { Id = 1, Name = "Bơ", IsActive = true, Customer = new Customer { FullName = "Chi" } },
            new Row { Id = 2, Name = "Cam", IsActive = false, Customer = new Customer { FullName = "An" } },
            new Row { Id = 3, Name = "Anh đào", IsActive = true, Customer = new Customer { FullName = "Bình" } },
        ];

        private static long[] Sort(string predicate, bool reverse)
        {
            var param = new SmartTableParam
            {
                Pagination = new Pagination { Start = 0, Number = 10 },
                Search = new Search(),
                Sort = new Sort { Predicate = predicate, Reverse = reverse },
            };
            return Rows.AsQueryable().ToSmartTableResult(param).Items.Select(x => x.Id).ToArray();
        }

        [Fact]
        public void SortsByPropertyIgnoringCase()
        {
            Assert.Equal([3, 1, 2], Sort("name", false));
            Assert.Equal([2, 1, 3], Sort("Name", true));
        }

        [Fact]
        public void SortsByNavigationPath()
        {
            Assert.Equal([2, 3, 1], Sort("Customer.FullName", false));
        }

        [Fact]
        public void BreaksTiesByNewestId()
        {
            Assert.Equal([3, 1, 2], Sort("IsActive", true));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("DoesNotExist")]
        [InlineData("Customer.Nope")]
        public void FallsBackToNewestFirstForUnknownOrMissingPredicate(string predicate)
        {
            Assert.Equal([3, 2, 1], Sort(predicate, false));
        }
    }
}

using System;
using System.Linq;
using System.Text.Json.Nodes;
using VibeCommerce.Infrastructure.Web.SmartTable;
using Xunit;

namespace VibeCommerce.Infrastructure.Tests
{
    public class GridFilterTests
    {
        private static readonly DateOnly Today = new DateOnly(2026, 12, 2);

        // Store zone defaults to Asia/Ho_Chi_Minh (UTC+7): a store day starts at 17:00 UTC the day before.
        private static DateTimeOffset StoreMidnight(int year, int month, int day) => new DateTimeOffset(year, month, day, 0, 0, 0, TimeSpan.FromHours(7));

        [Fact]
        public void ThirtyDays_CountsToday_AndEndsAtTomorrowsStoreMidnight()
        {
            var (from, to) = GridFilter.ParseDateRange("30d", Today);

            Assert.Equal(StoreMidnight(2026, 11, 3), from);
            Assert.Equal(StoreMidnight(2026, 12, 3), to);
        }

        [Fact]
        public void Today_IsOneStoreDay()
        {
            var (from, to) = GridFilter.ParseDateRange("today", Today);

            Assert.Equal(StoreMidnight(2026, 12, 2), from);
            Assert.Equal(StoreMidnight(2026, 12, 3), to);
        }

        [Fact]
        public void CustomRange_IncludesBothDays_AndEitherSideIsOptional()
        {
            Assert.Equal((StoreMidnight(2026, 11, 1), StoreMidnight(2026, 12, 1)), GridFilter.ParseDateRange("2026-11-01..2026-11-30", Today));
            Assert.Equal((StoreMidnight(2026, 11, 1), (DateTimeOffset?)null), GridFilter.ParseDateRange("2026-11-01..", Today));
            Assert.Equal(((DateTimeOffset?)null, StoreMidnight(2026, 12, 1)), GridFilter.ParseDateRange("..2026-11-30", Today));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("yesterday")]
        [InlineData("2026-13-01..")]
        public void UnknownOrInvalidRange_FiltersNothing(string value)
        {
            Assert.Equal(((DateTimeOffset?)null, (DateTimeOffset?)null), GridFilter.ParseDateRange(value, Today));
        }

        [Fact]
        public void NumberRange_ParsesBothSides_AndIgnoresGarbage()
        {
            Assert.Equal((100000m, 500000m), GridFilter.ParseNumberRange("100000..500000"));
            Assert.Equal((100000m, (decimal?)null), GridFilter.ParseNumberRange("100000.."));
            Assert.Equal(((decimal?)null, (decimal?)null), GridFilter.ParseNumberRange("abc..x"));
        }

        [Fact]
        public void WhereInNumberRange_IncludesBothEnds()
        {
            var prices = new[] { 50m, 100m, 300m, 500m, 900m }.AsQueryable();

            Assert.Equal(new[] { 100m, 300m, 500m }, prices.WhereInNumberRange(x => x, "100..500").ToArray());
        }

        private class SampleFilter
        {
            public string Created { get; set; }
            public long[] CategoryIds { get; set; }
        }

        [Fact]
        public void ReadFilter_MapsTheSearchObject_OrReturnsAnEmptyFilter()
        {
            var param = new SmartTableParam { Search = new Search { PredicateObject = (JsonObject)JsonNode.Parse("{\"Created\":\"7d\",\"CategoryIds\":[3,7]}") } };

            var filter = param.ReadFilter<SampleFilter>();

            Assert.Equal("7d", filter.Created);
            Assert.Equal(new long[] { 3, 7 }, filter.CategoryIds);
            Assert.NotNull(new SmartTableParam().ReadFilter<SampleFilter>());
        }
    }
}

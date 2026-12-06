using System.Linq;
using System.Threading.Tasks;
using MockQueryable.Moq;
using Moq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using Xunit;

namespace VibeCommerce.Module.Core.Tests.Services;

public class LocationValidatorTests
{
    private readonly LocationValidator _validator;

    public LocationValidatorTests()
    {
        var countries = new Mock<IRepositoryWithTypedId<Country, string>>();
        countries.Setup(r => r.Query()).Returns(() => new[]
        {
            new Country("VN") { Name = "Việt Nam", IsShippingEnabled = true },
            new Country("US") { Name = "United States", IsShippingEnabled = false }
        }.ToList().BuildMock());
        var states = new Mock<IRepository<StateOrProvince>>();
        states.Setup(r => r.Query()).Returns(() => new[]
        {
            new StateOrProvince(79) { CountryId = "VN", Name = "Hồ Chí Minh" },
            new StateOrProvince(1) { CountryId = "VN", Name = "Hà Nội" },
            new StateOrProvince(500) { CountryId = "US", Name = "Washington" }
        }.ToList().BuildMock());
        var districts = new Mock<IRepository<District>>();
        districts.Setup(r => r.Query()).Returns(() => new[]
        {
            new District(25747) { StateOrProvinceId = 79, Name = "Phường Sài Gòn" },
            new District(4) { StateOrProvinceId = 1, Name = "Phường Ba Đình" }
        }.ToList().BuildMock());
        _validator = new LocationValidator(countries.Object, states.Object, districts.Object);
    }

    [Theory]
    [InlineData("VN", 79, 25747L, true, null)]
    [InlineData("VN", 79, null, true, null)]
    [InlineData(null, 79, null, true, LocationErrors.CountryNotFound)]
    [InlineData("XX", 79, null, true, LocationErrors.CountryNotFound)]
    [InlineData("US", 500, null, true, LocationErrors.CountryNotShippable)]
    [InlineData("US", 500, null, false, null)]
    [InlineData("VN", 500, null, true, LocationErrors.StateNotInCountry)]
    [InlineData("VN", 999, null, true, LocationErrors.StateNotInCountry)]
    [InlineData("VN", 79, 26734L, true, LocationErrors.DistrictNotInState)]
    [InlineData("VN", 79, 4L, true, LocationErrors.DistrictNotInState)]
    public async Task Check_Validates_Country_State_And_District(string country, long state, long? district, bool shipping, string expected)
    {
        Assert.Equal(expected, await _validator.Check(country, state, district, shipping));
    }

    [Fact]
    public void Every_Code_Has_A_Message()
    {
        Assert.All(
            new[] { LocationErrors.CountryNotFound, LocationErrors.CountryNotShippable, LocationErrors.StateNotInCountry, LocationErrors.DistrictNotInState },
            code => Assert.False(string.IsNullOrEmpty(LocationErrors.Message(code))));
        Assert.Null(LocationErrors.Message("something-else"));
    }
}

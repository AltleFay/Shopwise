using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class ShopEligibilityTests
{
    [Theory]
    [InlineData("SeedShop", false, 0, false, true)]
    [InlineData("Dresser", true, 0, false, false)]
    [InlineData("Catalogue", false, 0, false, false)]
    [InlineData("Furniture Catalogue", false, 0, false, false)]
    [InlineData("JojaFurnitureCatalogue", false, 0, false, false)]
    [InlineData("ReturnedDonations", true, 0, false, false)]
    [InlineData("FishTank", true, 0, false, false)]
    [InlineData("SomeModShop", false, 3, false, false)]   // any shop with tabs
    [InlineData("SeedShop", false, 0, true, false)]       // read-only
    [InlineData(null, false, 0, false, true)]
    public void IsEligible_Matrix(string? id, bool storage, int tabs, bool readOnly, bool expected)
        => Assert.Equal(expected, ShopEligibility.IsEligible(id, storage, tabs, readOnly));
}

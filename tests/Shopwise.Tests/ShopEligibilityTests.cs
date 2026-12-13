using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class ShopEligibilityTests
{
    [Theory]
    [InlineData("SeedShop", false, 0, false, true, ScreenKind.ItemShop)]
    [InlineData(null, false, 0, false, true, ScreenKind.ItemShop)]
    [InlineData("SeedShop", false, 0, false, false, ScreenKind.ItemShop)]          // the setting only affects storage
    [InlineData("Dresser", true, 6, false, true, ScreenKind.FurnitureStorage)]
    [InlineData("FF/Poplinp.ArmoryCabinet.armory_cabinet", true, 6, false, true, ScreenKind.FurnitureStorage)]
    [InlineData("FF/Some.Storage", true, 0, false, true, ScreenKind.FurnitureStorage)] // modded storage without tabs
    [InlineData("Dresser", true, 6, false, false, ScreenKind.None)]                // setting off
    [InlineData("Dresser", true, 6, true, true, ScreenKind.None)]                  // read-only
    [InlineData("FF/Some.Shop", false, 3, false, true, ScreenKind.None)]           // not storage, has tabs
    [InlineData("ReturnedDonations", true, 0, false, true, ScreenKind.None)]
    [InlineData("FishTank", true, 0, false, true, ScreenKind.None)]
    [InlineData("Catalogue", false, 0, false, true, ScreenKind.None)]
    [InlineData("Furniture Catalogue", false, 0, false, true, ScreenKind.None)]
    [InlineData("JojaFurnitureCatalogue", false, 0, false, true, ScreenKind.None)]
    [InlineData("SomeModShop", false, 3, false, true, ScreenKind.None)]            // any shop with tabs
    [InlineData("SeedShop", false, 0, true, true, ScreenKind.None)]                // read-only
    public void Classify_Matrix(string? id, bool storage, int tabs, bool readOnly, bool storageToolbar, ScreenKind expected) =>
        Assert.Equal(expected, ShopEligibility.Classify(id, storage, tabs, readOnly, storageToolbar));
}

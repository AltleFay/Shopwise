using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class ControllerRulesTests
{
    [Theory]
    [InlineData(0, 4, 1, 1)]
    [InlineData(3, 4, 1, 0)]  // next from the last wraps to All
    [InlineData(0, 4, -1, 3)] // previous from All wraps to the last
    [InlineData(2, 4, -1, 1)]
    [InlineData(0, 1, 1, 0)]  // only All: stays
    [InlineData(0, 1, -1, 0)]
    public void StepWrapsAround(int current, int count, int delta, int expected) =>
        Assert.Equal(expected, ControllerRules.Step(current, count, delta));

    [Theory]
    [InlineData(-1, 4, 1, 1)]
    [InlineData(-1, 4, -1, 3)]
    [InlineData(7, 4, 1, 1)]
    public void UnknownCurrentCountsAsFirst(int current, int count, int delta, int expected) =>
        Assert.Equal(expected, ControllerRules.Step(current, count, delta));

    [Fact] public void EmptyListGivesZero() => Assert.Equal(0, ControllerRules.Step(0, 0, 1));

    [Fact]
    public void ItemShopSorts() =>
        Assert.Equal(new[] { SortMode.Default, SortMode.NameAsc, SortMode.PriceAsc, SortMode.PriceDesc }, ControllerRules.SortModes(ScreenKind.ItemShop));

    [Fact]
    public void StorageSorts() =>
        Assert.Equal(new[] { SortMode.Default, SortMode.NameAsc, SortMode.RecentlyStored }, ControllerRules.SortModes(ScreenKind.FurnitureStorage));

    [Fact]
    public void StorageSortWraps() =>
        Assert.Equal(SortMode.Default, ControllerRules.NextSort(SortMode.RecentlyStored, ScreenKind.FurnitureStorage));

    [Theory]
    [InlineData("NameAsc", ScreenKind.FurnitureStorage, SortMode.NameAsc)]
    [InlineData("PriceAsc", ScreenKind.FurnitureStorage, SortMode.Default)]
    [InlineData("RecentlyStored", ScreenKind.ItemShop, SortMode.Default)]
    [InlineData("nonsense", ScreenKind.ItemShop, SortMode.Default)]
    [InlineData(null, ScreenKind.ItemShop, SortMode.Default)]
    public void ReadSort_Matrix(string? saved, ScreenKind kind, SortMode expected) =>
        Assert.Equal(expected, ControllerRules.ReadSort(saved, kind));

    [Fact]
    public void NextSortCyclesInDropDownOrder()
    {
        Assert.Equal(SortMode.NameAsc, ControllerRules.NextSort(SortMode.Default, ScreenKind.ItemShop));
        Assert.Equal(SortMode.PriceAsc, ControllerRules.NextSort(SortMode.NameAsc, ScreenKind.ItemShop));
        Assert.Equal(SortMode.PriceDesc, ControllerRules.NextSort(SortMode.PriceAsc, ScreenKind.ItemShop));
        Assert.Equal(SortMode.Default, ControllerRules.NextSort(SortMode.PriceDesc, ScreenKind.ItemShop));
    }

    [Fact] public void ControllerButtonsAlwaysAct() => Assert.True(ControllerRules.HandlesPress(true, true));
    [Fact] public void KeyboardKeysActWhenSearchIsNotTyping() => Assert.True(ControllerRules.HandlesPress(false, false));
    [Fact] public void KeyboardKeysTypeIntoSearch() => Assert.False(ControllerRules.HandlesPress(false, true));
}

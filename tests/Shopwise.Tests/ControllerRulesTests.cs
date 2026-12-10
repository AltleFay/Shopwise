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
    public void SortModesListEveryModeInDropDownOrder() =>
        Assert.Equal(new[] { SortMode.Default, SortMode.NameAsc, SortMode.PriceAsc, SortMode.PriceDesc }, ControllerRules.SortModes);

    [Fact]
    public void NextSortCyclesInDropDownOrder()
    {
        Assert.Equal(SortMode.NameAsc, ControllerRules.NextSort(SortMode.Default));
        Assert.Equal(SortMode.PriceAsc, ControllerRules.NextSort(SortMode.NameAsc));
        Assert.Equal(SortMode.PriceDesc, ControllerRules.NextSort(SortMode.PriceAsc));
        Assert.Equal(SortMode.Default, ControllerRules.NextSort(SortMode.PriceDesc));
    }

    [Fact] public void ControllerButtonsAlwaysAct() => Assert.True(ControllerRules.HandlesPress(true, true));
    [Fact] public void KeyboardKeysActWhenSearchIsNotTyping() => Assert.True(ControllerRules.HandlesPress(false, false));
    [Fact] public void KeyboardKeysTypeIntoSearch() => Assert.False(ControllerRules.HandlesPress(false, true));
}

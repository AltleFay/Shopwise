using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class ClickIntentTests
{
    static string Describe(Intent intent) => intent switch
    {
        BuyIntent buy => $"Buy:{buy.Count}",
        OpenPickerIntent => "Picker",
        ToggleFavouriteIntent => "Fav",
        NoIntent => "None",
        _ => "Unknown",
    };

    [Theory]
    [InlineData(false, false, false, false, "Buy:1")]
    [InlineData(false, true,  false, false, "Buy:5")]
    [InlineData(false, true,  true,  false, "Buy:25")]
    [InlineData(false, false, true,  false, "Buy:1")]   // Ctrl alone keeps vanilla 1
    [InlineData(false, false, false, true,  "Fav")]     // Alt + left-click
    [InlineData(true,  false, false, false, "Picker")]
    [InlineData(true,  true,  false, false, "Picker")]  // modifiers don't change right-click
    public void DefaultMapping(bool right, bool shift, bool ctrl, bool fav, string expected) =>
        Assert.Equal(expected, Describe(ClickIntentResolver.Resolve(right, new(shift, ctrl, fav), ClickAction.Buy1, ClickAction.BulkPicker)));

    [Fact]
    public void LeftBulkPickerWithoutModifiersOpensPicker() =>
        Assert.Equal("Picker", Describe(ClickIntentResolver.Resolve(false, new(false, false, false), ClickAction.BulkPicker, ClickAction.Nothing)));

    [Fact]
    public void RightNothingGivesNoIntent() =>
        Assert.Equal("None", Describe(ClickIntentResolver.Resolve(true, new(false, false, false), ClickAction.Buy1, ClickAction.Nothing)));

    [Fact]
    public void RightToggleFavouriteGivesFav() =>
        Assert.Equal("Fav", Describe(ClickIntentResolver.Resolve(true, new(false, false, false), ClickAction.Buy1, ClickAction.ToggleFavourite)));

    [Fact]
    public void FavouriteHeldWithRightClickDoesNotToggle() =>
        Assert.NotEqual("Fav", Describe(ClickIntentResolver.Resolve(true, new(false, false, true), ClickAction.Buy1, ClickAction.BulkPicker)));

    [Theory]
    [InlineData("BulkPicker", ClickAction.BulkPicker)]
    [InlineData("bulkpicker", ClickAction.BulkPicker)]
    [InlineData("Buy7", ClickAction.Buy1)]
    [InlineData("99", ClickAction.Buy1)]
    [InlineData("", ClickAction.Buy1)]
    [InlineData(null, ClickAction.Buy1)]
    public void ParseFallsBackOnUnknownValues(string? value, ClickAction expected) =>
        Assert.Equal(expected, ClickActions.Parse(value, ClickAction.Buy1));
}

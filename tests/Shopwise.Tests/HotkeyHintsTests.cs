using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class HotkeyHintsTests
{
    [Fact]
    public void DefaultsListBuyPickerAndFavourite()
    {
        var lines = HotkeyHints.Build(ClickAction.Buy1, ClickAction.BulkPicker, bagFree: false, bulkKeyBound: false);
        Assert.Equal(new[]
        {
            new HintLine(HintInput.Click, HintAction.Buy1),
            new HintLine(HintInput.ShiftClick, HintAction.Buy5),
            new HintLine(HintInput.CtrlShiftClick, HintAction.Buy25),
            new HintLine(HintInput.RightClick, HintAction.Picker),
            new HintLine(HintInput.FavouriteClick, HintAction.Favourite),
        }, lines);
    }

    [Fact]
    public void SwappedActionsFollowTheConfig()
    {
        var lines = HotkeyHints.Build(ClickAction.BulkPicker, ClickAction.Buy1, bagFree: false, bulkKeyBound: false);
        Assert.Contains(new HintLine(HintInput.Click, HintAction.Picker), lines);
        Assert.Contains(new HintLine(HintInput.RightClick, HintAction.Buy1), lines);
        Assert.DoesNotContain(new HintLine(HintInput.ShiftClick, HintAction.Buy5), lines);
    }

    [Fact]
    public void NothingActionsListOnlyTheFavouriteModifier()
    {
        var lines = HotkeyHints.Build(ClickAction.Nothing, ClickAction.Nothing, bagFree: false, bulkKeyBound: false);
        Assert.Equal(new[] { new HintLine(HintInput.FavouriteClick, HintAction.Favourite) }, lines);
    }

    [Fact]
    public void BagFreeRowsListOnlyFavouriteToggles()
    {
        var lines = HotkeyHints.Build(ClickAction.Buy1, ClickAction.BulkPicker, bagFree: true, bulkKeyBound: true);
        Assert.Equal(new[] { new HintLine(HintInput.FavouriteClick, HintAction.Favourite) }, lines);
    }

    [Fact]
    public void BoundBulkKeyIsListed()
    {
        var lines = HotkeyHints.Build(ClickAction.Buy1, ClickAction.Nothing, bagFree: false, bulkKeyBound: true);
        Assert.Contains(new HintLine(HintInput.BulkKeyPress, HintAction.Picker), lines);
    }

    [Fact]
    public void UnboundFavouriteModifierIsNotListed()
    {
        var lines = HotkeyHints.Build(ClickAction.Buy1, ClickAction.BulkPicker, bagFree: false, bulkKeyBound: false, favouriteModBound: false);
        Assert.DoesNotContain(lines, l => l.Input == HintInput.FavouriteClick);
        Assert.Equal(4, lines.Count);
    }

    [Fact]
    public void GamepadDropsShiftLinesAndNamesTheFavouriteButton()
    {
        var lines = HotkeyHints.Build(ClickAction.Buy1, ClickAction.BulkPicker, bagFree: false, bulkKeyBound: false, gamepad: true);
        Assert.Equal(new[]
        {
            new HintLine(HintInput.Click, HintAction.Buy1),
            new HintLine(HintInput.RightClick, HintAction.Picker),
            new HintLine(HintInput.FavouriteButton, HintAction.Favourite),
        }, lines);
    }

    [Fact]
    public void GamepadWithUnboundFavouriteButtonListsNoFavouriteLine()
    {
        var lines = HotkeyHints.Build(ClickAction.Buy1, ClickAction.BulkPicker, bagFree: false, bulkKeyBound: false, favouriteModBound: false, gamepad: true);
        Assert.DoesNotContain(lines, l => l.Input is HintInput.FavouriteButton or HintInput.FavouriteClick);
    }

    [Fact]
    public void GamepadBagFreeRowListsOnlyTheFavouriteButton()
    {
        var lines = HotkeyHints.Build(ClickAction.Buy1, ClickAction.BulkPicker, bagFree: true, bulkKeyBound: true, gamepad: true);
        Assert.Equal(new[] { new HintLine(HintInput.FavouriteButton, HintAction.Favourite) }, lines);
    }

    [Fact]
    public void StorageRowsListTakeAndFavourite() => Assert.Equal(
        new[] { new HintLine(HintInput.Click, HintAction.Take), new HintLine(HintInput.FavouriteClick, HintAction.Favourite) },
        HotkeyHints.BuildStorage(favouriteModBound: true, gamepad: false));

    [Fact]
    public void StorageRowsOnAController() => Assert.Equal(
        new[] { new HintLine(HintInput.Click, HintAction.Take), new HintLine(HintInput.FavouriteButton, HintAction.Favourite) },
        HotkeyHints.BuildStorage(favouriteModBound: true, gamepad: true));

    [Fact]
    public void StorageRowsWithoutAFavouriteKey() => Assert.Equal(
        new[] { new HintLine(HintInput.Click, HintAction.Take) },
        HotkeyHints.BuildStorage(favouriteModBound: false, gamepad: false));
}

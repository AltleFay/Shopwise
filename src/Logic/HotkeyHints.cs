using System.Collections.Generic;

namespace Shopwise.Logic;

/// <summary>The input of a hotkey hint line.</summary>
/// <remarks>On a controller, Click is the A button and RightClick the X button; FavouriteButton is the controller Favourite button.</remarks>
public enum HintInput { Click, ShiftClick, CtrlShiftClick, RightClick, FavouriteClick, BulkKeyPress, FavouriteButton }

/// <summary>What the input does in a hotkey hint line.</summary>
public enum HintAction { Buy1, Buy5, Buy25, Picker, Favourite, Take }

/// <summary>One hotkey hint line: "Click: buy 1".</summary>
public record HintLine(HintInput Input, HintAction Action);

/// <summary>Works out which hotkey hint lines apply to a stock row from the configured click actions.</summary>
public static class HotkeyHints
{
    /// <summary>The lines for a Furniture Storage row: a click always takes the item, whatever the shop click actions are.</summary>
    public static IReadOnlyList<HintLine> BuildStorage(bool favouriteModBound, bool gamepad)
    {
        var lines = new List<HintLine> { new(HintInput.Click, HintAction.Take) };
        if (favouriteModBound)
            lines.Add(new HintLine(gamepad ? HintInput.FavouriteButton : HintInput.FavouriteClick, HintAction.Favourite));
        return lines;
    }

    /// <summary>
    /// The lines for a stock row, in display order. A Bag-free Purchase row keeps vanilla buying, so
    /// it only lists what Shopwise still does there: the Favourite toggles.
    /// </summary>
    /// <param name="favouriteModBound">Whether the Favourite input is bound: the modifier key, or with <paramref name="gamepad"/> the controller Favourite button.</param>
    /// <param name="gamepad">The player uses a controller: no Shift lines, and the Favourite line names the controller button.</param>
    public static IReadOnlyList<HintLine> Build(ClickAction leftAction, ClickAction rightAction, bool bagFree, bool bulkKeyBound, bool favouriteModBound = true, bool gamepad = false)
    {
        var lines = new List<HintLine>();

        switch (leftAction)
        {
            case ClickAction.Buy1 when !bagFree:
                lines.Add(new HintLine(HintInput.Click, HintAction.Buy1));
                // A controller has no Shift: the picker covers other amounts there.
                if (!gamepad)
                {
                    lines.Add(new HintLine(HintInput.ShiftClick, HintAction.Buy5));
                    lines.Add(new HintLine(HintInput.CtrlShiftClick, HintAction.Buy25));
                }
                break;
            case ClickAction.BulkPicker when !bagFree:
                lines.Add(new HintLine(HintInput.Click, HintAction.Picker));
                break;
            case ClickAction.ToggleFavourite:
                lines.Add(new HintLine(HintInput.Click, HintAction.Favourite));
                break;
        }

        switch (rightAction)
        {
            case ClickAction.Buy1 when !bagFree:
                lines.Add(new HintLine(HintInput.RightClick, HintAction.Buy1));
                break;
            case ClickAction.BulkPicker when !bagFree:
                lines.Add(new HintLine(HintInput.RightClick, HintAction.Picker));
                break;
            case ClickAction.ToggleFavourite:
                lines.Add(new HintLine(HintInput.RightClick, HintAction.Favourite));
                break;
        }

        // The Favourite modifier always toggles on a left click (on a controller, the Favourite
        // button on the selected row), unless nothing is bound to it.
        if (favouriteModBound)
            lines.Add(new HintLine(gamepad ? HintInput.FavouriteButton : HintInput.FavouriteClick, HintAction.Favourite));

        if (bulkKeyBound && !bagFree)
            lines.Add(new HintLine(HintInput.BulkKeyPress, HintAction.Picker));

        return lines;
    }
}

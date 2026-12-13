using System;

namespace Shopwise.Logic;

/// <summary>What a stock row click is configured to do.</summary>
public enum ClickAction { Buy1, BulkPicker, ToggleFavourite, Nothing }

/// <summary>Reads a configured click action.</summary>
public static class ClickActions
{
    /// <summary>The named action, ignoring case, or <paramref name="fallback"/> when Shopwise doesn't know the name.</summary>
    public static ClickAction Parse(string? value, ClickAction fallback) =>
        Enum.TryParse(value, ignoreCase: true, out ClickAction action) && Enum.IsDefined(action) ? action : fallback;
}

/// <summary>The modifier keys held during a click. FavouriteHeld is the Favourite modifier.</summary>
public record Modifiers(bool Shift, bool Ctrl, bool FavouriteHeld);

/// <summary>The result of a click on a stock row.</summary>
public abstract record Intent;

/// <summary>Buy Count units of the clicked row.</summary>
public record BuyIntent(int Count) : Intent;

/// <summary>Open the Bulk Purchase picker for the clicked row.</summary>
public record OpenPickerIntent : Intent;

/// <summary>Toggle the clicked row's Favourite state.</summary>
public record ToggleFavouriteIntent : Intent;

/// <summary>The click does nothing.</summary>
public record NoIntent : Intent;

/// <summary>Maps a click to an Intent.</summary>
public static class ClickIntentResolver
{
    /// <summary>
    /// A left click with the Favourite modifier always toggles a Favourite. Otherwise the button's action decides.
    /// Shift buys 5 and Shift with Ctrl buys 25, but only when the action is Buy1. Modifiers never change a right click.
    /// </summary>
    public static Intent Resolve(bool rightButton, Modifiers mods, ClickAction leftAction, ClickAction rightAction)
    {
        if (!rightButton && mods.FavouriteHeld)
            return new ToggleFavouriteIntent();

        var action = rightButton ? rightAction : leftAction;
        return action switch
        {
            ClickAction.Buy1 => new BuyIntent(BuyCount(rightButton, mods)),
            ClickAction.BulkPicker => new OpenPickerIntent(),
            ClickAction.ToggleFavourite => new ToggleFavouriteIntent(),
            _ => new NoIntent(),
        };
    }

    static int BuyCount(bool rightButton, Modifiers mods)
    {
        if (rightButton)
            return 1;
        if (mods.Shift && mods.Ctrl)
            return 25;
        return mods.Shift ? 5 : 1;
    }
}

using StardewValley;
using StardewValley.Menus;

namespace Shopwise.UI;

/// <summary>Closing helper for the popups Shopwise opens over the shop.</summary>
internal static class ChildMenu
{
    /// <summary>
    /// Closes the popup without a sound. On a controller the cursor then goes back to the shop
    /// control it is snapped to: the popup moved the cursor onto its own buttons, and a stray A
    /// press at that spot would click a stock row instead.
    /// </summary>
    public static void Exit(IClickableMenu popup)
    {
        IClickableMenu? parent = popup.GetParentMenu();
        popup.exitThisMenuNoSound();
        if (Game1.options.SnappyMenus && parent is not null && parent.GetChildMenu() is null)
            parent.snapCursorToCurrentSnappedComponent();
    }
}

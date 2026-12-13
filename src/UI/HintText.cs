using System.Linq;
using System.Text.RegularExpressions;
using Shopwise.Game;
using Shopwise.Logic;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;
using StardewValley.Tools;

namespace Shopwise.UI;

/// <summary>Builds the hotkey hint lines for a stock row from the current config, so a settings change shows at once.</summary>
internal static class HintText
{
    /// <summary>The hint lines for the row item, one per line. Empty when no hint applies.</summary>
    public static string Build(ShopMenu menu, ISalable item)
    {
        ModConfig config = ModEntry.Config;
        bool gamepad = ShopSession.UsingGamepad;
        SButton favourite = gamepad ? config.ControllerFavourite : config.FavouriteModifier;
        var lines = Sessions.Get(menu)?.Kind == ScreenKind.FurnitureStorage
            ? HotkeyHints.BuildStorage(favourite != SButton.None, gamepad)
            : HotkeyHints.Build(config.LeftClick(), config.RightClick(), PurchaseService.IsBagFree(menu, item), config.BulkKey.IsBound, favourite != SButton.None, gamepad);
        return string.Join("\n", lines.Select(line => Format(line, gamepad)));
    }

    /// <summary>
    /// True when the item draws its own description in a tooltip and ignores the text it is given
    /// (the drawTooltip of Ring, Boots and MeleeWeapon), so hints added to that text never show.
    /// </summary>
    public static bool TooltipIgnoresText(ISalable item) => item is Ring or Boots or MeleeWeapon;

    private static string Format(HintLine line, bool gamepad)
    {
        var t = ModEntry.ModHelper.Translation;
        string input = line.Input switch
        {
            // The game sends the controller's A and X buttons to the shop as left and right clicks.
            HintInput.Click => t.Get(gamepad ? "hint.input.buttonA" : "hint.input.click"),
            HintInput.ShiftClick => t.Get("hint.input.shiftClick"),
            HintInput.CtrlShiftClick => t.Get("hint.input.ctrlShiftClick"),
            HintInput.RightClick => t.Get(gamepad ? "hint.input.buttonX" : "hint.input.rightClick"),
            HintInput.FavouriteClick => t.Get("hint.input.favourite", new { key = ButtonName(ModEntry.Config.FavouriteModifier) }),
            HintInput.FavouriteButton => t.Get("hint.input.button", new { key = ButtonName(ModEntry.Config.ControllerFavourite) }),
            _ => t.Get("hint.input.bulkKey", new { key = ModEntry.Config.BulkKey.ToString() }),
        };
        string action = t.Get("hint.action." + char.ToLowerInvariant(line.Action.ToString()[0]) + line.Action.ToString().Substring(1));
        return t.Get("hint.line", new { input, action });
    }

    /// <summary>A readable button name: LeftAlt becomes "Left Alt".</summary>
    private static string ButtonName(SButton button) => Regex.Replace(button.ToString(), "(?<=[a-z0-9])(?=[A-Z])", " ");
}

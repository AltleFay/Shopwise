using System.Linq;
using System.Text.RegularExpressions;
using Shopwise.Game;
using Shopwise.Logic;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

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
        var lines = HotkeyHints.Build(config.LeftClickAction, config.RightClickAction, PurchaseService.IsBagFree(menu, item), config.BulkKey.IsBound, favourite != SButton.None, gamepad);
        return string.Join("\n", lines.Select(line => Format(line, gamepad)));
    }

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

using System;
using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework.Input;
using Shopwise.Game;
using Shopwise.Logic;
using StardewValley;
using StardewValley.Menus;

namespace Shopwise.Patches;

/// <summary>
/// Hides typing keys from everything that reads the keyboard state while Shop Search holds the
/// keyboard, so other mods' letter hotkeys do not fire mid-word.
/// </summary>
/// <remarks>
/// SMAPI's Suppress is not enough: mods that check a KeybindList or read ButtonsChanged see the
/// raw press anyway (Renamer on ";", Smooth Camera on "K"). SMAPI builds every input event from
/// InputState.GetKeyboardState, called once per tick in SInputState.TrueUpdate, so filtering its
/// result hides the key from SMAPI events, other mods and vanilla alike. Typed text still reaches
/// the search box: KeyboardDispatcher gets characters and Backspace from the window's text-input
/// events, not from this state. Ctrl combinations are left alone, so Ctrl+V paste still works.
/// </remarks>
internal static class KeyboardPatches
{
    public static void Apply(Harmony harmony)
    {
        harmony.Patch(
            original: AccessTools.Method(typeof(InputState), nameof(InputState.GetKeyboardState)),
            postfix: new HarmonyMethod(typeof(KeyboardPatches), nameof(GetKeyboardState_Postfix)));
    }

    private static void GetKeyboardState_Postfix(ref KeyboardState __result)
    {
        try
        {
            if (!SearchHoldsKeyboard())
                return;
            if (__result.IsKeyDown(Keys.LeftControl) || __result.IsKeyDown(Keys.RightControl))
                return;

            Keys[] pressed = __result.GetPressedKeys();
            if (!pressed.Any(k => KeyRules.IsTypingKey((int)k)))
                return;

            Keys[] kept = pressed.Where(k => !KeyRules.IsTypingKey((int)k)).ToArray();
            __result = new KeyboardState(kept, __result.CapsLock, __result.NumLock);
        }
        catch (Exception ex)
        {
            ModEntry.LogErrorOnce("Hiding typed keys from other mods", ex);
        }
    }

    /// <summary>Whether the bare Item Shop is open and its search box holds the keyboard.</summary>
    private static bool SearchHoldsKeyboard() =>
        Game1.activeClickableMenu is ShopMenu shop
        && shop.GetChildMenu() is null
        && Game1.textEntry is null
        && Sessions.Get(shop) is { } session
        && session.SearchBox.Selected
        && Game1.keyboardDispatcher.Subscriber == session.SearchBox;
}

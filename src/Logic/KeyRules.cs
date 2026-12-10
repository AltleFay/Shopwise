namespace Shopwise.Logic;

/// <summary>What Escape does on the bare Item Shop (a popup handles its own keys).</summary>
public enum EscapeOutcome { ClearSearch, CloseShop }

/// <summary>Keyboard rules for the Item Shop.</summary>
public static class KeyRules
{
    /// <summary>Escape clears a non-empty Shop Search first, then closes the Item Shop.</summary>
    public static EscapeOutcome OnEscape(string search) =>
        search.Length > 0 ? EscapeOutcome.ClearSearch : EscapeOutcome.CloseShop;

    /// <summary>
    /// While Shop Search takes typed text, every real keyboard key is swallowed so the vanilla menu
    /// does not act on it (E would close the shop, W/A/S/D would move the controller cursor).
    /// Escape is never swallowed. A key the game sends for a controller button is not a keyboard
    /// press and is never swallowed, so B still closes the shop and the d-pad still moves.
    /// </summary>
    public static bool SwallowKey(bool typing, bool fromKeyboard, bool isEscape) =>
        typing && fromKeyboard && !isEscape;

    /// <summary>
    /// Whether a keyboard key types text (letters, digits, number pad, punctuation, space,
    /// Backspace). While Shop Search takes typing these are hidden from the game and other mods,
    /// so a mod hotkey on a letter does not fire mid-word. Escape, Enter, Tab, arrows, function keys
    /// and modifiers are not typing keys and stay visible. Codes are XNA Keys values.
    /// </summary>
    public static bool IsTypingKey(int keyCode) =>
        keyCode is 8 or 32                    // Back, Space
        || keyCode is >= 48 and <= 57         // D0-D9
        || keyCode is >= 65 and <= 90         // A-Z
        || keyCode is >= 96 and <= 111        // NumPad0-9, Multiply, Add, Separator, Subtract, Decimal, Divide
        || keyCode is >= 186 and <= 192       // OemSemicolon .. OemTilde
        || keyCode is >= 219 and <= 223       // OemOpenBrackets .. Oem8
        || keyCode is 226;                    // OemBackslash
}

using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class KeyRulesTests
{
    [Fact] public void EscapeClearsSearchBeforeClosingShop() => Assert.Equal(EscapeOutcome.ClearSearch, KeyRules.OnEscape("x"));
    [Fact] public void EscapeWithEmptySearchClosesShop() => Assert.Equal(EscapeOutcome.CloseShop, KeyRules.OnEscape(""));

    [Fact] public void TypingSwallowsKeyboardKeys() => Assert.True(KeyRules.SwallowKey(typing: true, fromKeyboard: true, isEscape: false));
    [Fact] public void TypingLetsEscapeThrough() => Assert.False(KeyRules.SwallowKey(typing: true, fromKeyboard: true, isEscape: true));
    [Fact] public void TypingLetsControllerButtonsThrough() => Assert.False(KeyRules.SwallowKey(typing: true, fromKeyboard: false, isEscape: false));
    [Fact] public void NotTypingSwallowsNothing() => Assert.False(KeyRules.SwallowKey(typing: false, fromKeyboard: true, isEscape: false));

    [Theory]
    [InlineData(65, true)]   // A
    [InlineData(69, true)]   // E
    [InlineData(90, true)]   // Z
    [InlineData(48, true)]   // D0
    [InlineData(96, true)]   // NumPad0
    [InlineData(32, true)]   // Space
    [InlineData(8, true)]    // Back
    [InlineData(189, true)]  // OemMinus
    [InlineData(226, true)]  // OemBackslash
    [InlineData(27, false)]  // Escape
    [InlineData(13, false)]  // Enter
    [InlineData(9, false)]   // Tab
    [InlineData(112, false)] // F1
    [InlineData(37, false)]  // Left
    [InlineData(160, false)] // LeftShift
    [InlineData(162, false)] // LeftControl
    [InlineData(164, false)] // LeftAlt
    public void IsTypingKey(int keyCode, bool expected) =>
        Assert.Equal(expected, KeyRules.IsTypingKey(keyCode));
}

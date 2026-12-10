using System;

namespace Shopwise.Logic;

/// <summary>What a press on the buy control does.</summary>
public enum PickerPress { Buy, AskConfirm }

/// <summary>
/// The amount chosen in the purchase picker. <see cref="Amount"/> stays in 1..<see cref="Max"/>,
/// or is 0 when <see cref="Max"/> is 0 (nothing can be bought).
/// </summary>
public sealed class AmountPicker
{
    private long buffer;
    private bool typing;

    public AmountPicker(int max, int start)
    {
        Max = Math.Max(0, max);
        buffer = Math.Clamp((long)start, 1, Math.Max(1, Max));
    }

    /// <summary>The largest amount that can be chosen.</summary>
    public int Max { get; }

    /// <summary>The chosen amount.</summary>
    public int Amount => Max == 0 ? 0 : (int)Math.Clamp(buffer, 1, Max);

    /// <summary>True after a Big Purchase press, until the second press, a change, or a cancel.</summary>
    public bool AwaitingConfirm { get; private set; }

    /// <summary>Adds <paramref name="delta"/> to the amount, clamped to 1..<see cref="Max"/>.</summary>
    public void Step(int delta)
    {
        buffer = Math.Clamp(Amount + (long)delta, 1, Math.Max(1, Max));
        typing = false;
        AwaitingConfirm = false;
    }

    /// <summary>Sets the amount to <see cref="Max"/> (0 when nothing can be bought).</summary>
    public void SetToMax()
    {
        buffer = Math.Max(1, Max);
        typing = false;
        AwaitingConfirm = false;
    }

    /// <summary>
    /// Types a digit. The first digit after opening or a Step replaces the amount, and later
    /// digits append. Non-digits are ignored.
    /// </summary>
    public void TypeDigit(char digit)
    {
        if (digit < '0' || digit > '9')
            return;

        var value = digit - '0';
        buffer = typing ? Math.Min(buffer * 10 + value, Max) : value;
        typing = true;
        AwaitingConfirm = false;
    }

    /// <summary>Removes the last typed digit. Removing the last one leaves the amount at 1.</summary>
    public void Backspace()
    {
        buffer /= 10;
        typing = true;
        AwaitingConfirm = false;
    }

    /// <summary>
    /// Handles a press on the buy control. A Big Purchase asks for confirmation first, and the
    /// next press buys. Any other purchase buys at once. When <see cref="Max"/> is 0 the press
    /// reports Buy and the caller must check that <see cref="Amount"/> is above 0.
    /// </summary>
    public PickerPress Press(bool isBigPurchase)
    {
        if (!isBigPurchase || AwaitingConfirm)
        {
            AwaitingConfirm = false;
            return PickerPress.Buy;
        }

        AwaitingConfirm = true;
        return PickerPress.AskConfirm;
    }
}

namespace Shopwise.Logic;

/// <param name="Enabled">Whether the confirmation is asked at all.</param>
/// <param name="SharePercent">A purchase is big when it costs at least this percent of what is held.</param>
/// <param name="GoldFloor">Gold purchases below this many gold are never big.</param>
public record ConfirmSettings(bool Enabled, int SharePercent, int GoldFloor);

public static class BigPurchaseRule
{
    /// <summary>
    /// True when the purchase is big. The gold part is big when it reaches the gold floor and its
    /// share of held gold reaches <see cref="ConfirmSettings.SharePercent"/>. The trade part is big
    /// when its share of held trade items reaches the percent. Either part being big makes the
    /// purchase big.
    /// </summary>
    public static bool NeedsConfirm(int goldTotal, int goldHeld, int tradeTotal, int tradeHeld, ConfirmSettings settings)
    {
        if (!settings.Enabled)
            return false;

        var goldBig = goldTotal > 0
            && goldTotal >= settings.GoldFloor
            && (long)goldTotal * 100 >= (long)goldHeld * settings.SharePercent;

        var tradeBig = tradeTotal > 0
            && (long)tradeTotal * 100 >= (long)tradeHeld * settings.SharePercent;

        return goldBig || tradeBig;
    }
}

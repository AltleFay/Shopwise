using System;

namespace Shopwise.Logic;

/// <summary>
/// Why a purchase is capped. Declared in priority order: earlier reasons win ties. The limits
/// that money cannot change (one stack per purchase, shop stock) come first, so an item that is
/// sold one at a time says so instead of blaming the money. NotEnoughGold means the shop's own
/// currency, which is gold, Qi Coins, Qi Gems or star tokens.
/// </summary>
public enum LimitReason { StackLimit, StockLimit, BagFull, NotEnoughTradeItems, NotEnoughGold }

/// <param name="FitInBag">How many fit in the bag (<see cref="BagFit.HowManyFit"/>).</param>
/// <param name="Gold">Gold held.</param>
/// <param name="UnitPrice">Gold per unit. 0 means the item costs no gold.</param>
/// <param name="TradeHeld">Trade items held.</param>
/// <param name="TradePerUnit">Trade items per unit. 0 means no trade item is needed.</param>
/// <param name="Stock">Units in stock. <see cref="int.MaxValue"/> means infinite.</param>
/// <param name="MaxStack">The item's maximum stack size.</param>
public record LimitInput(int FitInBag, int Gold, int UnitPrice, int TradeHeld, int TradePerUnit, int Stock, int MaxStack);

public static class PurchaseLimits
{
    /// <summary>
    /// Returns the most units that can be bought and the limit that caps it. The gold limit
    /// applies only when <see cref="LimitInput.UnitPrice"/> is above 0, and the trade limit only
    /// when <see cref="LimitInput.TradePerUnit"/> is above 0. Infinite stock is not a limit.
    /// </summary>
    public static (int Max, LimitReason Reason) Compute(LimitInput input)
    {
        var best = (Max: Clamp(input.MaxStack), Reason: LimitReason.StackLimit);

        if (input.Stock != int.MaxValue)
            best = Lower(best, (Clamp(input.Stock), LimitReason.StockLimit));

        best = Lower(best, (Clamp(input.FitInBag), LimitReason.BagFull));

        if (input.TradePerUnit > 0)
            best = Lower(best, (Clamp(input.TradeHeld / input.TradePerUnit), LimitReason.NotEnoughTradeItems));

        if (input.UnitPrice > 0)
            best = Lower(best, (Clamp(input.Gold / input.UnitPrice), LimitReason.NotEnoughGold));

        return best;
    }

    /// <summary>
    /// Whether the item can never be bought more than one at a time (one per stack, or one left
    /// in stock), whatever money or bag space the player has. Such items get no amount picker.
    /// </summary>
    public static bool OnlyOneAtATime(LimitInput input) => Math.Min(input.Stock, input.MaxStack) <= 1;

    // Keeps the current best on ties, so the earlier (higher priority) reason wins.
    private static (int Max, LimitReason Reason) Lower((int Max, LimitReason Reason) best, (int Max, LimitReason Reason) candidate) =>
        candidate.Max < best.Max ? candidate : best;

    private static int Clamp(long value) => (int)Math.Clamp(value, 0L, int.MaxValue);
}

using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class PurchaseLimitsTests
{
    // Lowest limit wins and names its reason.
    [Fact] public void BagLimit() => Assert.Equal((19, LimitReason.BagFull), PurchaseLimits.Compute(new(19, 10_000, 10, 0, 0, int.MaxValue, 999)));
    [Fact] public void GoldLimit() => Assert.Equal((12, LimitReason.NotEnoughGold), PurchaseLimits.Compute(new(999, 125, 10, 0, 0, int.MaxValue, 999)));
    [Fact] public void TradeOnlyUsesTradeItems() => Assert.Equal((3, LimitReason.NotEnoughTradeItems), PurchaseLimits.Compute(new(999, 0, 0, 16, 5, int.MaxValue, 999)));
    [Fact] public void TradeOnlyFreeGoldDoesNotDivideByZero() => Assert.Equal(999, PurchaseLimits.Compute(new(999, 0, 0, 100_000, 5, int.MaxValue, 999)).Max);
    [Fact] public void StockLimit() => Assert.Equal((2, LimitReason.StockLimit), PurchaseLimits.Compute(new(999, 10_000, 10, 0, 0, 2, 999)));
    [Fact] public void InfiniteStockCapsAtMaxStack() => Assert.Equal((999, LimitReason.StackLimit), PurchaseLimits.Compute(new(int.MaxValue, int.MaxValue, 1, 0, 0, int.MaxValue, 999)));
    // Ties go to the limit that will not change: a one-of item says so instead of blaming the money.
    [Fact] public void StackWinsTieWithMoney() => Assert.Equal((1, LimitReason.StackLimit), PurchaseLimits.Compute(new(36, 85, 80, 0, 0, int.MaxValue, 1)));
    [Fact] public void StockWinsTieWithMoney() => Assert.Equal((1, LimitReason.StockLimit), PurchaseLimits.Compute(new(36, 85, 80, 0, 0, 1, 999)));
    [Fact] public void BagWinsTieWithMoneyAtZero() => Assert.Equal((0, LimitReason.BagFull), PurchaseLimits.Compute(new(0, 0, 80, 0, 0, int.MaxValue, 999)));
    [Theory]
    [InlineData(int.MaxValue, 1, true)]
    [InlineData(1, 999, true)]
    [InlineData(0, 999, true)]
    [InlineData(2, 999, false)]
    [InlineData(int.MaxValue, 999, false)]
    public void OnlyOneAtATime(int stock, int maxStack, bool expected) =>
        Assert.Equal(expected, PurchaseLimits.OnlyOneAtATime(new(36, 1_000_000, 10, 0, 0, stock, maxStack)));
    [Fact] public void NothingAffordableIsZero() => Assert.Equal((0, LimitReason.NotEnoughGold), PurchaseLimits.Compute(new(999, 5, 10, 0, 0, int.MaxValue, 999)));
}

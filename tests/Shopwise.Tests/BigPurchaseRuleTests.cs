using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class BigPurchaseRuleTests
{
    // Defaults: 25%, 500g floor.
    static readonly ConfirmSettings On = new(true, 25, 500);

    [Fact] public void UnderFloorNeverAsks() => Assert.False(BigPurchaseRule.NeedsConfirm(400, 1_000, 0, 0, On));
    [Fact] public void FloorWinsForPoorPlayer() => Assert.True(BigPurchaseRule.NeedsConfirm(500, 1_000, 0, 0, On));
    [Fact] public void ShareScalesWithGold()
    {
        Assert.False(BigPurchaseRule.NeedsConfirm(24_999, 100_000, 0, 0, On));
        Assert.True(BigPurchaseRule.NeedsConfirm(25_000, 100_000, 0, 0, On));
    }
    [Fact] public void TradeItemsUseShareOnly() => Assert.True(BigPurchaseRule.NeedsConfirm(0, 0, 30, 100, On));
    [Fact] public void Disabled() => Assert.False(BigPurchaseRule.NeedsConfirm(99_999, 100_000, 0, 0, On with { Enabled = false }));
}

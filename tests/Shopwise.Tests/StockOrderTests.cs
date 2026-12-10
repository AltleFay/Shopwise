using System.Collections.Generic;
using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class StockOrderTests
{
    [Fact]
    public void KeepsFirstSeenOrderAcrossSyncs()
    {
        var order = new StockOrder<string>();

        order.Sync(new[] { "a", "b", "c" });
        Assert.Equal(new[] { "a", "b", "c" }, order.Ordered);

        order.Sync(new[] { "c", "a" });
        Assert.Equal(new[] { "a", "c" }, order.Ordered);

        order.Sync(new[] { "a", "c", "d" });
        Assert.Equal(new[] { "a", "c", "d" }, order.Ordered);
    }

    [Fact]
    public void IgnoresDuplicatesInInput()
    {
        var order = new StockOrder<string>();

        order.Sync(new[] { "a", "b", "a" });

        Assert.Equal(new[] { "a", "b" }, order.Ordered);
    }
}

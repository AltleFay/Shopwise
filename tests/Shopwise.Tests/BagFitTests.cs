using System.Collections.Generic;
using System.Linq;
using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class BagFitTests
{
    [Fact]
    public void StackRoomAndEmptySlots() => Assert.Equal(19 + 999, BagFit.HowManyFit(new SlotInfo[] { new(false, true, 980), new(true, false, 0), new(false, false, 5) }, 999));

    [Fact]
    public void FullBagFitsZero() => Assert.Equal(0, BagFit.HowManyFit(new SlotInfo[] { new(false, false, 1), new(false, true, 999) }, 999));

    [Fact]
    public void ManyEmptySlotsDoNotOverflow() => Assert.Equal(int.MaxValue, BagFit.HowManyFit(Enumerable.Repeat(new SlotInfo(true, false, 0), 40).ToList(), int.MaxValue));
}

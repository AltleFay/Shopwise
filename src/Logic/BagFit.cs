using System;
using System.Collections.Generic;

namespace Shopwise.Logic;

/// <summary>What one inventory slot looks like to the purchase logic.</summary>
/// <param name="Empty">True when the slot holds nothing.</param>
/// <param name="SameItem">True when the slot holds the item being bought.</param>
/// <param name="Stack">How many the slot already holds.</param>
public record SlotInfo(bool Empty, bool SameItem, int Stack);

public static class BagFit
{
    /// <summary>
    /// Counts how many of an item fit in the bag: free room in matching stacks plus a full
    /// stack for every empty slot. The result saturates at <see cref="int.MaxValue"/>.
    /// </summary>
    public static int HowManyFit(IReadOnlyList<SlotInfo> slots, int maxStack)
    {
        long total = 0;
        foreach (var slot in slots)
        {
            if (slot.Empty)
                total += maxStack;
            else if (slot.SameItem)
                total += Math.Max(0, maxStack - slot.Stack);
        }

        return (int)Math.Min(total, int.MaxValue);
    }
}

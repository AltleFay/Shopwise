using System;
using System.Collections.Generic;
using System.Linq;

namespace Shopwise.Logic;

/// <summary>Sort and controller button rules for the toolbar.</summary>
public static class ControllerRules
{
    private static readonly SortMode[] ItemShopModes = { SortMode.Default, SortMode.NameAsc, SortMode.PriceAsc, SortMode.PriceDesc };

    /// <summary>Stored items have no price, and only storage knows when an item was put away.</summary>
    private static readonly SortMode[] StorageModes = { SortMode.Default, SortMode.NameAsc, SortMode.RecentlyStored };

    /// <summary>Every Sort the screen offers, in drop-down order. The Sort drop-down and <see cref="NextSort"/> both use it.</summary>
    public static IReadOnlyList<SortMode> SortModes(ScreenKind kind) =>
        kind == ScreenKind.FurnitureStorage ? StorageModes : ItemShopModes;

    /// <summary>The saved Sort, or Default when it is missing, unknown or not offered on this screen.</summary>
    public static SortMode ReadSort(string? saved, ScreenKind kind) =>
        Enum.TryParse(saved, out SortMode sort) && SortModes(kind).Contains(sort) ? sort : SortMode.Default;

    /// <summary>
    /// Steps through a list of <paramref name="count"/> choices by <paramref name="delta"/>, wrapping
    /// around at both ends. A <paramref name="current"/> outside the list (a chosen Category that
    /// sold out) counts as the first choice. Returns 0 for an empty list.
    /// </summary>
    public static int Step(int current, int count, int delta)
    {
        if (count <= 0)
            return 0;
        int from = current >= 0 && current < count ? current : 0;
        int next = (from + delta) % count;
        return next < 0 ? next + count : next;
    }

    /// <summary>The Sort after <paramref name="current"/>, in drop-down order, wrapping from the last back to Default.</summary>
    public static SortMode NextSort(SortMode current, ScreenKind kind)
    {
        List<SortMode> modes = SortModes(kind).ToList();
        return modes[Step(modes.IndexOf(current), modes.Count, 1)];
    }

    /// <summary>
    /// Whether a bound controller action runs for a press. Controller buttons always do. A keyboard
    /// key bound to one is left alone while Shop Search takes typed text, so the key types instead.
    /// </summary>
    public static bool HandlesPress(bool isControllerButton, bool searchTakesText) =>
        isControllerButton || !searchTakesText;
}

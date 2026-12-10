using System;
using System.Collections.Generic;

namespace Shopwise.Logic;

/// <summary>Controller button rules for the Item Shop toolbar.</summary>
public static class ControllerRules
{
    private static readonly SortMode[] Modes = Enum.GetValues<SortMode>();

    /// <summary>Every Sort in drop-down order. The Sort drop-down and <see cref="NextSort"/> both use it.</summary>
    public static IReadOnlyList<SortMode> SortModes => Modes;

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
    public static SortMode NextSort(SortMode current)
    {
        return Modes[Step(Array.IndexOf(Modes, current), Modes.Length, 1)];
    }

    /// <summary>
    /// Whether a bound controller action runs for a press. Controller buttons always do. A keyboard
    /// key bound to one is left alone while Shop Search takes typed text, so the key types instead.
    /// </summary>
    public static bool HandlesPress(bool isControllerButton, bool searchTakesText) =>
        isControllerButton || !searchTakesText;
}

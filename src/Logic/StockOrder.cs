using System.Collections.Generic;

namespace Shopwise.Logic;

/// <summary>
/// Keeps Item Shop stock in the order it was first seen. Items that sell out are dropped,
/// and items that return (a buyback, for example) are appended at the end.
/// </summary>
public sealed class StockOrder<T> where T : notnull
{
    private readonly List<T> ordered = new();

    /// <summary>The stock in display order.</summary>
    public IReadOnlyList<T> Ordered => ordered.AsReadOnly();

    /// <summary>Makes the order match the current stock. Duplicates in <paramref name="current"/> are ignored.</summary>
    public void Sync(IEnumerable<T> current)
    {
        var present = new HashSet<T>(current);
        ordered.RemoveAll(item => !present.Contains(item));

        var known = new HashSet<T>(ordered);
        foreach (var item in current)
        {
            if (known.Add(item))
                ordered.Add(item);
        }
    }
}

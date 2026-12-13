using System;
using System.Collections.Generic;
using System.Linq;

namespace Shopwise.Logic;

/// <summary>Builds Favourite keys that an item ID alone can't tell apart.</summary>
public static class FavouriteKeys
{
    /// <summary>
    /// The key of an item made of others, such as a combined ring: every combined ring has the same
    /// ID, so the IDs inside it are added, sorted so the forge order doesn't matter. With nothing
    /// inside, the base key stays as it is.
    /// </summary>
    public static string Combined(string baseKey, IEnumerable<string> innerIds)
    {
        string inner = string.Join("+", innerIds.OrderBy(id => id, StringComparer.Ordinal));
        return inner.Length == 0 ? baseKey : baseKey + "#" + inner;
    }
}

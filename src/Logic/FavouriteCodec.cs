using System;
using System.Collections.Generic;
using System.Linq;

namespace Shopwise.Logic;

/// <summary>Stores the set of Favourite keys as plain text, one key per line.</summary>
public static class FavouriteCodec
{
    /// <summary>Returns the keys sorted and separated by newlines.</summary>
    public static string Encode(IEnumerable<string> keys) =>
        string.Join("\n", keys.OrderBy(key => key, StringComparer.Ordinal));

    /// <summary>Returns the keys in stored text. Null, empty and blank lines are ignored.</summary>
    public static HashSet<string> Decode(string? stored)
    {
        var keys = new HashSet<string>();
        if (stored is null)
            return keys;

        foreach (var line in stored.Split('\n'))
        {
            var key = line.Trim();
            if (key.Length > 0)
                keys.Add(key);
        }
        return keys;
    }
}

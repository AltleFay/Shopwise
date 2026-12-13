using System;
using System.Collections.Generic;
using System.Linq;

namespace Shopwise.Logic;

/// <summary>One row of an Item Shop or Furniture Storage, reduced to what filtering and sorting need.</summary>
/// <param name="InnerNames">The names of the rings inside a combined ring, which Shop Search also matches.</param>
/// <param name="StoredIndex">The item's place in the furniture, oldest first, or -1 when unknown.</param>
public record ShopRow(int Index, string Name, int Price, string FavouriteKey, string CategoryKey, IReadOnlyList<string>? InnerNames = null, int StoredIndex = -1);

/// <summary>How the list is ordered. ControllerRules.SortModes says which screen offers which.</summary>
public enum SortMode { Default, NameAsc, PriceAsc, PriceDesc, RecentlyStored }

/// <summary>The Shop Search, Category, Favourite filter and Sort settings. A null CategoryKey means All.</summary>
public record ShopQuery(string Search, string? CategoryKey, bool FavouritesOnly, SortMode Sort);

/// <summary>Filters and orders Item Shop rows for display.</summary>
public static class ShopFilter
{
    /// <summary>Returns the Index of each row that passes the query, in display order.</summary>
    public static IReadOnlyList<int> Apply(IReadOnlyList<ShopRow> rows, ShopQuery query, IReadOnlySet<string> favourites)
    {
        var search = query.Search.Trim();
        var filtered = rows.Where(row =>
            MatchesSearch(row, search)
            && (query.CategoryKey is null || row.CategoryKey == query.CategoryKey)
            && (!query.FavouritesOnly || favourites.Contains(row.FavouriteKey)));

        IEnumerable<ShopRow> sorted = query.Sort switch
        {
            SortMode.NameAsc => filtered.OrderBy(row => row.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(row => row.Index),
            SortMode.PriceAsc => filtered.OrderBy(row => row.Price)
                .ThenBy(row => row.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(row => row.Index),
            SortMode.PriceDesc => filtered.OrderByDescending(row => row.Price)
                .ThenBy(row => row.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(row => row.Index),
            SortMode.RecentlyStored => filtered.OrderByDescending(row => row.StoredIndex)
                .ThenBy(row => row.Index),
            _ => filtered,
        };

        return sorted.Select(row => row.Index).ToList();
    }

    private static bool MatchesSearch(ShopRow row, string search) =>
        row.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)
        || row.InnerNames?.Any(name => name.Contains(search, StringComparison.CurrentCultureIgnoreCase)) == true;

    /// <summary>The Category keys that at least one row uses, in Categories.DisplayOrder order.</summary>
    public static IReadOnlyList<string> CategoriesPresent(IReadOnlyList<ShopRow> rows)
    {
        var present = new HashSet<string>(rows.Select(row => row.CategoryKey));
        return Categories.DisplayOrder.Where(present.Contains).ToList();
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Shopwise.Logic;
using StardewValley;
using StardewValley.Menus;

namespace Shopwise.Game;

/// <summary>Turns Item Shop stock into the rows that ShopFilter works on.</summary>
internal static class ShopRows
{
    /// <summary>
    /// The facts of each stock item, read once when the item first appears. Shop stock items are
    /// created per shop opening, so this lives as long as the session that shows them.
    /// </summary>
    private static readonly ConditionalWeakTable<ISalable, ItemFacts> FactsCache = new();

    /// <summary>
    /// One row per item in <paramref name="ordered"/>. Each row's Index is the item's position in
    /// that list. For Furniture Storage, <paramref name="storedIndexes"/> gives each item's place
    /// in the furniture, oldest first.
    /// </summary>
    public static IReadOnlyList<ShopRow> Build(ShopMenu menu, IReadOnlyList<ISalable> ordered, IReadOnlyDictionary<ISalable, int>? storedIndexes = null)
    {
        var rows = new List<ShopRow>(ordered.Count);
        for (int i = 0; i < ordered.Count; i++)
        {
            ISalable item = ordered[i];
            int price = menu.itemPriceAndStock.TryGetValue(item, out var stock) ? stock.Price : item.salePrice();
            ItemFacts facts = FactsCache.GetValue(item, ItemFactsReader.Read);
            IReadOnlyList<string> innerNames = ItemFactsReader.InnerRings(item).Select(ring => ring.DisplayName).ToList();
            int storedIndex = storedIndexes is not null && storedIndexes.TryGetValue(item, out int stored) ? stored : -1;
            rows.Add(new ShopRow(i, item.DisplayName, price, ItemFactsReader.FavouriteKey(item), Categories.Resolve(facts), innerNames, storedIndex));
        }
        return rows;
    }
}

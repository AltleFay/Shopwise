using System;
using System.Collections.Generic;
using System.Linq;
using Shopwise.Logic;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace Shopwise.Game;

/// <summary>Reads the game data Shopwise needs to Categorise a shop item.</summary>
public static class ItemFactsReader
{
    private const int SeedCategory = -74;
    private const int FlowerCategory = -80;
    private const string TeaSaplingId = "(O)251";
    private const string MixedFlowerSeedsId = "(O)MixedFlowerSeeds";

    public static ItemFacts Read(ISalable item)
    {
        if (item is not Item real)
            return new ItemFacts(0, false, SeedKind.None);

        int category = real.Category;
        return new ItemFacts(category, item.IsRecipe, category == SeedCategory ? ReadSeedKind(real.QualifiedItemId, real.ItemId) : SeedKind.None);
    }

    /// <summary>Stable Favourite key: the qualified item ID, suffixed with #recipe for recipes and with the IDs of the rings inside for combined rings.</summary>
    public static string FavouriteKey(ISalable item)
    {
        string id = item is Item real ? real.QualifiedItemId : item.QualifiedItemId;
        if (item is CombinedRing)
            return FavouriteKeys.Combined(id, InnerRings(item).Select(ring => ring.QualifiedItemId));
        return item.IsRecipe ? id + "#recipe" : id;
    }

    /// <summary>
    /// The rings inside a combined ring, or none for any other item. Vanilla never nests combined
    /// rings, but a mod can, so nested ones are opened too.
    /// </summary>
    public static IReadOnlyList<Ring> InnerRings(ISalable item)
    {
        if (item is not CombinedRing combined)
            return Array.Empty<Ring>();
        return combined.combinedRings
            .Where(ring => ring is not null)
            .SelectMany(ring => ring is CombinedRing ? InnerRings(ring) : new[] { ring })
            .ToList();
    }

    private static SeedKind ReadSeedKind(string qualifiedId, string itemId)
    {
        if (qualifiedId == TeaSaplingId
            || Game1.fruitTreeData.ContainsKey(itemId)
            || Tree.GetWildTreeDataDictionary().Values.Any(tree => tree.SeedItemId == itemId || tree.SeedItemId == qualifiedId))
            return SeedKind.Tree;

        if (qualifiedId == MixedFlowerSeedsId)
            return SeedKind.Flower;

        if (Game1.cropData.TryGetValue(itemId, out var crop)
            && crop.HarvestItemId != null
            && ItemRegistry.GetData(crop.HarvestItemId)?.Category == FlowerCategory)
            return SeedKind.Flower;

        return SeedKind.Crop;
    }
}

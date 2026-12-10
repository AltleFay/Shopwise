using System.Linq;
using Shopwise.Logic;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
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

    /// <summary>Stable Favourite key: the qualified item ID, suffixed with #recipe for recipes.</summary>
    public static string FavouriteKey(ISalable item)
    {
        string id = item is Item real ? real.QualifiedItemId : item.QualifiedItemId;
        return item.IsRecipe ? id + "#recipe" : id;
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

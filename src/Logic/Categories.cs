using System.Collections.Generic;
using System.Linq;

namespace Shopwise.Logic;

public enum SeedKind { None, Crop, Tree, Flower }

/// <summary>What the game says about a shop item that decides its Category.</summary>
public sealed record ItemFacts(int Category, bool IsRecipe, SeedKind Seed);

/// <summary>Resolves shop items to Category keys and orders those keys for display.</summary>
public static class Categories
{
    public const string Recipes = "recipes";
    public const string CropSeeds = "seeds.crop";
    public const string TreeSaplings = "seeds.tree";
    public const string FlowerSeeds = "seeds.flower";
    public const string Other = "other";

    private const int SeedCategory = -74;
    private const int FertilizerCategory = -19;

    /// <summary>Vanilla Object category numbers Shopwise names. Seeds (-74) are split into three keys instead.</summary>
    public static readonly IReadOnlyList<int> KnownNumbers = new[]
    {
        -2, -4, -5, -6, -7, -8, -9, -12, -14, -15, -16, -18, -19, -20, -21, -22, -23, -24, -25, -26, -27, -28, -29,
        -74, -75, -79, -80, -81, -95, -96, -97, -98, -99, -100, -101, -102, -103
    };

    private static readonly HashSet<int> Known = new(KnownNumbers);

    public static IReadOnlyList<string> DisplayOrder { get; } = BuildOrder();

    public static string Resolve(ItemFacts facts)
    {
        if (facts.IsRecipe)
            return Recipes;
        if (facts.Category == SeedCategory)
            return facts.Seed switch
            {
                SeedKind.Tree => TreeSaplings,
                SeedKind.Flower => FlowerSeeds,
                _ => CropSeeds,
            };
        return Known.Contains(facts.Category) ? Key(facts.Category) : Other;
    }

    private static string Key(int number) => "cat." + number;

    private static List<string> BuildOrder()
    {
        var order = new List<string> { CropSeeds, TreeSaplings, FlowerSeeds, Key(FertilizerCategory) };
        order.AddRange(KnownNumbers
            .Where(n => n != SeedCategory && n != FertilizerCategory)
            .OrderBy(n => System.Math.Abs(n))
            .Select(Key));
        order.Add(Recipes);
        order.Add(Other);
        return order;
    }
}

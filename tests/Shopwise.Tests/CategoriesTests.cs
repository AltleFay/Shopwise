using System.Linq;
using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class CategoriesTests
{
    [Fact] public void RecipeWinsOverCategory() => Assert.Equal("recipes", Categories.Resolve(new(-7, true, SeedKind.None)));
    [Fact] public void SeedKindsSplit()
    {
        Assert.Equal("seeds.crop", Categories.Resolve(new(-74, false, SeedKind.Crop)));
        Assert.Equal("seeds.tree", Categories.Resolve(new(-74, false, SeedKind.Tree)));
        Assert.Equal("seeds.flower", Categories.Resolve(new(-74, false, SeedKind.Flower)));
    }
    [Fact] public void UnclassifiedSeedIsCropSeed() => Assert.Equal("seeds.crop", Categories.Resolve(new(-74, false, SeedKind.None)));
    [Fact] public void KnownCategoryKeepsNumber() => Assert.Equal("cat.-19", Categories.Resolve(new(-19, false, SeedKind.None)));
    [Fact] public void UnknownCategoryIsOther() => Assert.Equal("other", Categories.Resolve(new(0, false, SeedKind.None)));
    [Fact] public void DisplayOrderStartsWithSeedsEndsWithOther()
    {
        Assert.Equal(new[] { "seeds.crop", "seeds.tree", "seeds.flower" }, Categories.DisplayOrder.Take(3));
        Assert.Equal("other", Categories.DisplayOrder[^1]);
    }
}

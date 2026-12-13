using System;
using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class FavouriteKeysTests
{
    [Fact]
    public void InnerIdsAreSorted() =>
        Assert.Equal("(O)880#(O)517+(O)527", FavouriteKeys.Combined("(O)880", new[] { "(O)527", "(O)517" }));

    [Fact]
    public void ForgeOrderDoesNotMatter() =>
        Assert.Equal(
            FavouriteKeys.Combined("(O)880", new[] { "(O)517", "(O)527" }),
            FavouriteKeys.Combined("(O)880", new[] { "(O)527", "(O)517" }));

    [Fact]
    public void NoInnerRingsKeepsTheBaseKey() =>
        Assert.Equal("(O)880", FavouriteKeys.Combined("(O)880", Array.Empty<string>()));
}

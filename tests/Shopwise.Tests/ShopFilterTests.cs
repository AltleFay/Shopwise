using System.Collections.Generic;
using System.Linq;
using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class ShopFilterTests
{
    static readonly ShopRow[] Rows = {
        new(0, "Parsnip Seeds", 20, "(O)472", "seeds.crop"),
        new(1, "Cauliflower Seeds", 80, "(O)474", "seeds.crop"),
        new(2, "Basic Fertilizer", 100, "(O)368", "cat.-19"),
        new(3, "cauliflower Recipe", 50, "(O)x#recipe", "recipes"),
    };
    static readonly HashSet<string> NoFav = new();

    [Fact] public void SearchIgnoresCase() => Assert.Equal(new[] { 1, 3 }, ShopFilter.Apply(Rows, new("CAULI", null, false, SortMode.Default), NoFav));
    [Fact] public void FiltersCombine() => Assert.Equal(new[] { 1 }, ShopFilter.Apply(Rows, new("cauli", "seeds.crop", true, SortMode.Default), new HashSet<string> { "(O)474", "(O)368" }));
    [Fact] public void EmptySearchKeepsAll() => Assert.Equal(4, ShopFilter.Apply(Rows, new("", null, false, SortMode.Default), NoFav).Count);
    [Fact] public void PriceDescThenNameTieBreak() => Assert.Equal(new[] { 2, 1, 3, 0 }, ShopFilter.Apply(Rows, new("", null, false, SortMode.PriceDesc), NoFav));
    [Fact] public void NameAscIgnoresCase() => Assert.Equal(new[] { 2, 3, 1, 0 }, ShopFilter.Apply(Rows, new("", null, false, SortMode.NameAsc), NoFav));
    [Fact] public void DefaultKeepsShopOrder() => Assert.Equal(new[] { 0, 1, 2, 3 }, ShopFilter.Apply(Rows, new("", null, false, SortMode.Default), NoFav));
    [Fact] public void CategoriesPresentUsesDisplayOrder() => Assert.Equal(new[] { "seeds.crop", "cat.-19", "recipes" }, ShopFilter.CategoriesPresent(Rows));

    static readonly ShopRow[] Stored = {
        new(0, "Combined Ring", 0, "a", "cat.-96", new[] { "Iridium Band", "Lucky Ring" }, 1),
        new(1, "Iridium Band", 0, "b", "cat.-96", null, 0),
        new(2, "Cowboy Hat", 0, "c", "cat.-95", null, 2),
        new(3, "Unknown", 0, "d", "other"),
    };

    [Fact] public void SearchMatchesRingsInside() => Assert.Equal(new[] { 0, 1 }, ShopFilter.Apply(Stored, new("iridium", null, false, SortMode.Default), NoFav));
    [Fact] public void SearchDoesNotSpanTwoInnerNames() => Assert.Empty(ShopFilter.Apply(Stored, new("band lucky", null, false, SortMode.Default), NoFav));
    [Fact] public void RecentlyStoredPutsTheNewestFirst() => Assert.Equal(new[] { 2, 0, 1, 3 }, ShopFilter.Apply(Stored, new("", null, false, SortMode.RecentlyStored), NoFav));
}

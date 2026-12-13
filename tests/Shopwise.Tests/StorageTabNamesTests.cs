using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class StorageTabNamesTests
{
    [Theory]
    [InlineData(0, 48, "tab.all")]
    [InlineData(16, 48, "tab.hats")]
    [InlineData(32, 48, "tab.shirts")]
    [InlineData(48, 48, "tab.pants")]
    [InlineData(0, 64, "tab.boots")]
    [InlineData(16, 64, "tab.rings")]
    [InlineData(96, 48, null)] // a furniture catalogue tab
    public void KeyFor_Matrix(int x, int y, string? expected) => Assert.Equal(expected, StorageTabNames.KeyFor(x, y));
}

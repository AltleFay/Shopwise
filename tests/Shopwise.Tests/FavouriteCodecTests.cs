using System.Collections.Generic;
using System.Linq;
using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class FavouriteCodecTests
{
    [Fact]
    public void RoundTripKeepsEveryKey()
    {
        var keys = new HashSet<string> { "(O)472", "(BC)10#recipe" };

        Assert.Equal(keys, FavouriteCodec.Decode(FavouriteCodec.Encode(keys)));
    }

    [Fact]
    public void EncodeSortsKeys()
    {
        Assert.Equal("(BC)10#recipe\n(O)472", FavouriteCodec.Encode(new[] { "(O)472", "(BC)10#recipe" }));
    }

    [Fact]
    public void DecodeNullIsEmpty() => Assert.Empty(FavouriteCodec.Decode(null));

    [Fact]
    public void DecodeBlankLinesIsEmpty() => Assert.Empty(FavouriteCodec.Decode("\n \n"));
}

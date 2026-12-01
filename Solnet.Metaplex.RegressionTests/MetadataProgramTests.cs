using System.Text;
using Solnet.Metaplex.NFT.Library;
using Solnet.Wallet;
using Xunit;

namespace Solnet.Metaplex.RegressionTests;

public sealed class MetadataProgramTests
{
    private static readonly PublicKey Key = new(Enumerable.Repeat((byte)7, 32).ToArray());

    public static TheoryData<bool, bool, bool, bool, bool, bool> V3Cases
    {
        get
        {
            var cases = new TheoryData<bool, bool, bool, bool, bool, bool>();
            for (var mask = 0; mask < 64; mask++)
            {
                cases.Add((mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0,
                    (mask & 8) != 0, (mask & 16) != 0, (mask & 32) != 0);
            }
            return cases;
        }
    }

    [Theory]
    [MemberData(nameof(V3Cases))]
    public void DecodeV3PreservesMutableFlagAndOptionalFields(bool mutable, bool creators, bool collection, bool uses, bool details, bool rent)
    {
        var data = Encode(true, mutable, creators, collection, uses, details);
        var keys = Enumerable.Repeat(Key, rent ? 7 : 6).ToList();
        var indices = Enumerable.Range(0, keys.Count).Select(x => (byte)x).ToArray();

        var decoded = MetadataProgram.Decode(data, keys, indices);

        Assert.Equal("Create MetadataAccount V3", decoded.InstructionName);
        Assert.Equal((byte)(mutable ? 1 : 0), decoded.Values["isMutable"]);
        Assert.Equal("Tést", decoded.Values["name"]);
        Assert.Equal("TST", decoded.Values["symbol"]);
        Assert.Equal("https://example.com/nft.json", decoded.Values["uri"]);
        Assert.Equal(rent, decoded.Values.ContainsKey("SysVarRentKey"));
        if (creators)
        {
            var creator = Assert.Single(Assert.IsAssignableFrom<IList<Creator>>(decoded.Values["creators"]));
            Assert.Equal(Key, creator.key);
            Assert.Equal((byte)100, creator.share);
        }
        else
        {
            Assert.Null(decoded.Values["creators"]);
        }
        if (collection)
        {
            var value = Assert.IsType<Collection>(decoded.Values["collection"]);
            Assert.Equal(Key, value.key);
            Assert.True(value.verified);
        }
        else
        {
            Assert.Null(decoded.Values["collection"]);
        }
        if (uses)
        {
            var value = Assert.IsType<Uses>(decoded.Values["uses"]);
            Assert.Equal((byte)1, value.useMethod);
            Assert.Equal("4294967296", value.remaining);
            Assert.Equal("18446744073709551615", value.total);
        }
        else
        {
            Assert.Null(decoded.Values["uses"]);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DecodeV1KeepsItsOriginalLayout(bool mutable)
    {
        var decoded = MetadataProgram.Decode(Encode(false, mutable, true, false, false, false),
            Enumerable.Repeat(Key, 7).ToList(), [0, 1, 2, 3, 4, 5, 6]);

        Assert.Equal((byte)(mutable ? 1 : 0), decoded.Values["isMutable"]);
        Assert.False(decoded.Values.ContainsKey("collection"));
        Assert.False(decoded.Values.ContainsKey("uses"));
    }

    private static byte[] Encode(bool v3, bool mutable, bool creators, bool collection, bool uses, bool details)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        writer.Write((byte)(v3 ? 33 : 0));
        foreach (var text in new[] { "Tést", "TST", "https://example.com/nft.json" })
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            writer.Write(bytes.Length);
            writer.Write(bytes);
        }
        writer.Write((ushort)250);
        writer.Write(creators);
        if (creators)
        {
            writer.Write(1);
            writer.Write(Key.KeyBytes);
            writer.Write(true);
            writer.Write((byte)100);
        }
        if (v3)
        {
            writer.Write(collection);
            if (collection)
            {
                writer.Write(true);
                writer.Write(Key.KeyBytes);
            }
            writer.Write(uses);
            if (uses)
            {
                writer.Write((byte)1);
                writer.Write(4294967296UL);
                writer.Write(ulong.MaxValue);
            }
        }
        writer.Write(mutable);
        if (v3)
        {
            writer.Write(details);
            if (details)
            {
                writer.Write((byte)0);
                writer.Write(42UL);
            }
        }
        return stream.ToArray();
    }
}

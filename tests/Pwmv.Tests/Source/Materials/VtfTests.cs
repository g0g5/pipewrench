using System.Buffers.Binary;
using Pwmv.Core.Contracts;
using static Pwmv.Tests.Source.Materials.MaterialFixture;

namespace Pwmv.Tests.Source.Materials;

public sealed class VtfTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void ReadsBgraRowsWithoutIncludingTheThumbnail(int minor)
    {
        using var scene = new MaterialFixture();
        scene.Card("rows", Vtf.Image([
            1, 2, 3, 4, 5, 6, 7, 8,
            9, 10, 11, 12, 13, 14, 15, 16
        ], Vtf.Bgra, minor, 2, 2, Vtf.EightBitAlpha));
        var image = Albedo(scene.Resolve("rows"));
        Assert.Equal((2, 2), (image.Width, image.Height));
        Assert.Equal(new byte[]
        {
            3, 2, 1, 4, 7, 6, 5, 8,
            11, 10, 9, 12, 15, 14, 13, 16
        }, image.Rgba.ToArray());
    }

    [Fact]
    public void ResourceOffsetSelectsMipZeroAndFrameWithinMip()
    {
        using var scene = new MaterialFixture();
        byte[] file = Vtf.Image([
            1, 2, 3, 255, 4, 5, 6, 255, // both 1x1 mip tails
            111, 0, 0, 255, 112, 0, 0, 255,
            0, 211, 0, 255, 0, 212, 0, 255
        ], width: 2, frames: 2, mips: 2);
        // Insert padding between resources. The high-res image is not adjacent
        // to the thumbnail. Add a trailing sentinel to also catch reads from EOF.
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(92), 120);
        scene.Texture("flip", [.. file[..104], .. new byte[16], .. file[104..], .. new byte[8]]);
        scene.Vmt("first", "UnlitGeneric { $basetexture ink/flip }");
        scene.Vmt("second", "UnlitGeneric { $basetexture ink/flip $frame 1 }");
        var first = Albedo(scene.Resolve("first"));
        var second = Albedo(scene.Resolve("second", 1));
        Assert.Equal((2, 1), (first.Width, first.Height));
        Assert.Equal(new byte[] { 111, 0, 0, 255, 112, 0, 0, 255 }, first.Rgba.ToArray());
        Assert.Equal(new byte[] { 0, 211, 0, 255, 0, 212, 0, 255 }, second.Rgba.ToArray());
    }

    // RGB565 endpoints red and green, selectors 0,1,2,3 in every row.
    private static readonly byte[] Block = [0, 0xf8, 0xe0, 7, 0xe4, 0xe4, 0xe4, 0xe4];

    [Theory]
    [InlineData(Vtf.Dxt1)]
    [InlineData(Vtf.Dxt3)]
    [InlineData(Vtf.Dxt5)]
    public void DxtDecodesSelectorsAndAlphaIndependently(int format)
    {
        using var scene = new MaterialFixture();
        byte[] alpha = format switch
        {
            Vtf.Dxt3 => [0x50, 0xfa, 0x50, 0xfa, 0x50, 0xfa, 0x50, 0xfa],
            Vtf.Dxt5 => [17, 91, 0x88, 0x0f, 0, 0, 0, 0], // A0, A1, 0, 255 (indices 0,1,6,7)
            _ => []
        };
        scene.Card("block", Vtf.Image([.. alpha, .. Block], format, width: 4, height: 4,
            flags: format == Vtf.Dxt1 ? 0 : Vtf.EightBitAlpha));
        var image = Albedo(scene.Resolve("block"));
        Assert.Equal((4, 4, 64), (image.Width, image.Height, image.Rgba.Length));
        byte[] a = format switch
        {
            Vtf.Dxt3 => [0, 85, 170, 255],
            Vtf.Dxt5 => [17, 91, 0, 255],
            _ => [255, 255, 255, 255]
        };
        Assert.Equal(new byte[]
        {
            255, 0, 0, a[0], 0, 255, 0, a[1], 170, 85, 0, a[2], 85, 170, 0, a[3]
        }, image.Rgba.Span[..16].ToArray());
    }

    [Theory]
    [InlineData("sdk2013sp", Vtf.Dxt1)]
    [InlineData("sdk2013mp", Vtf.Dxt1)]
    [InlineData("sdk2013sp", Vtf.Dxt5)]
    [InlineData("sdk2013mp", Vtf.Dxt5)]
    public void ChangingOnlyTheMinorVersionTo75TriggersMaterialFallback(string baseline, int format)
    {
        using var scene = new MaterialFixture(baseline);
        byte[] data = format == Vtf.Dxt1 ? Block : [255, 0, 0, 0, 0, 0, 0, 0, .. Block];
        byte[] file = Vtf.Image(data, format, width: 4, height: 4);
        scene.Card("supported", file);
        file[8] = 5;
        scene.Card("newer", file);
        var newer = scene.Resolve("newer", 1);
        Assert.Equal("UnlitGeneric", newer.Shader);
        Assert.Equal(BlendMode.Opaque, newer.Blend);
        Assert.Contains(newer.Warnings, w => w.Code == "material_fallback");
        Assert.Equal(64, Albedo(scene.Resolve("supported")).Rgba.Length);
    }

    [Theory]
    [InlineData("signature")]
    [InlineData("truncated")]
    [InlineData("offset")]
    [InlineData("overlap")]
    [InlineData("zeroFrames")]
    [InlineData("format")]
    public void InvalidTextureDataDoesNotEscapeTheMaterialBoundary(string fault)
    {
        using var scene = new MaterialFixture();
        var bytes = Vtf.Image(Block, Vtf.Dxt1, width: 4, height: 4);
        switch (fault)
        {
            case "signature": bytes[0] = 0; break;
            case "truncated": bytes = bytes[..^1]; break;
            case "offset": BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(92), uint.MaxValue); break;
            // Both the DXT1 thumbnail and the main image occupy one 8-byte block.
            case "overlap": bytes.AsSpan(84, 4).CopyTo(bytes.AsSpan(92)); break;
            case "zeroFrames": bytes[24] = 0; break;
            case "format": BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(52), 9999); break;
            default: throw new ArgumentOutOfRangeException(nameof(fault));
        }
        scene.Card("invalid", bytes, "$translucent 1");
        scene.Card("valid", Vtf.Solid(50, 60, 70));
        var result = scene.Resolve("invalid");
        Assert.Equal(BlendMode.Opaque, result.Blend);
        Assert.Contains(result.Warnings, w => w.Code == "material_fallback");
        Assert.Equal(new byte[] { 50, 60, 70, 255 }, Albedo(scene.Resolve("valid", 1)).Rgba.ToArray());
        scene.Files.AssertClosed();
    }
}

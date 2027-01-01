using System.Buffers.Binary;
using System.Numerics;
using Pwmv.Core.Contracts;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.FM;

public sealed class SourceShadingTests
{
    [Theory]
    // The SP and MP model previews leave UnlitGeneric mode 1 unchanged.
    // The positive additive control lives in H/UnlitDetailTests.cs.
    [InlineData(1, 0xff0000)]
    [InlineData(2, 0xbbbc00)]
    [InlineData(3, 0x00ff00)]
    [InlineData(4, 0x00ff00)]
    [InlineData(5, 0xffff00)]
    [InlineData(6, 0xffff00)]
    [InlineData(7, 0x000000)]
    [InlineData(8, 0x000000)]
    [InlineData(9, 0xff0000)]
    public void DetailRgbAndAlphaUseTheSelectedCombineMode(int mode, int expected)
    {
        using var scene = new MaterialFixture();
        scene.Texture("detail", Vtf.Solid(0, 255, 0, 128));
        scene.Card("layer", Vtf.Solid(255, 0, 0, 0), $"$detail ink/detail $detailblendmode {mode}");
        var material = scene.Resolve("layer");
        Assert.Empty(material.Warnings);
        using var warp = Warp();
        warp.Draw(Shot(Quad(material))).Expect(64, 48, (uint)expected);
    }

    [Fact]
    public void AlphaOwnedByTintDoesNotAlsoBlendWithBackground()
    {
        using var scene = new MaterialFixture();
        const string flags = "$blendtintbybasealpha 1 $blendtintcoloroverbase 1 $color \"[0 1 0]\" $translucent 1";
        scene.Card("low", Vtf.Solid(255, 0, 0, 0), flags, "VertexLitGeneric");
        scene.Card("high", Vtf.Solid(255, 0, 0), flags, "VertexLitGeneric");
        var low = scene.Resolve("low");
        Assert.Equal(BlendMode.Opaque, low.Blend);
        using var warp = Warp();
        warp.Draw(Shot(Quad(low))).Expect(64, 48, 0xff0000);
        warp.Draw(Shot(Quad(scene.Resolve("high", 1)))).Expect(64, 48, 0x00ff00);
    }

    [Fact]
    public void NamedCubeSelectsTheVisibleFaceAndFrameAndUsesInverseBaseAlpha()
    {
        using var scene = new MaterialFixture();
        var faces = new byte[48];
        faces[24] = 255; // frame 1, +X
        var cube = Vtf.Image(faces, frames: 2, flags: Vtf.EnvMap);
        BinaryPrimitives.WriteInt16LittleEndian(cube.AsSpan(26), -1);
        scene.Texture("sky", cube);
        scene.Card("panel", Vtf.Solid(0, 0, 0, 128),
            "$envmap ink/sky $envmapframe 1 $basealphaenvmapmask 1 $alphatest 1 $alphatestreference .9");
        var material = scene.Resolve("panel");
        Assert.Empty(material.Warnings);
        Assert.Equal(BlendMode.Opaque, material.Blend);
        using var warp = Warp();
        warp.Draw(Shot(Quad(material))).Expect(64, 48, 0xbb0000);
    }

    [Theory]
    [InlineData("$gammacolorread 1", 188)]
    [InlineData("$linearwrite 1", 55)]
    [InlineData("$gammacolorread 1 $linearwrite 1", 128)]
    public void UnlitCanControlReadAndWriteTransfersIndependently(string options, int gray)
    {
        using var scene = new MaterialFixture();
        scene.Card("panel", Vtf.Solid(128, 128, 128), options);
        var material = scene.Resolve("panel");
        Assert.Empty(material.Warnings);
        using var warp = Warp();
        warp.Draw(Shot(Quad(material))).Expect(64, 48, 0x010101 * (uint)gray);
    }

    [Fact]
    public void NonSquareTextureInterpolatesBetweenTwoAuthoredTailLevels()
    {
        using var scene = new MaterialFixture();
        byte[] mip1 = [255, 0, 0, 255, 255, 0, 0, 255];
        scene.Card("panel", Vtf.Image([0, 255, 0, 255, .. mip1, .. new byte[32]], width: 4, height: 2, mips: 3, flags: 2));
        var mesh = Quad(scene.Resolve("panel"));
        var v = mesh.Vertices.ToArray().Select(vertex => vertex with
        {
            Uv = new Vector2(vertex.Uv.X * 16 * MathF.Pow(2, 1.5f), .5f)
        }).ToArray();
        using var warp = Warp();
        warp.Draw(Shot(mesh with { Vertices = v })).Expect(64, 48, 0xbcbc00);
    }
}

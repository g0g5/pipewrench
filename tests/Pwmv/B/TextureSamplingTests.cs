using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Pwmv.Core.Contracts;
using Pwmv.Core.Rendering;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.B;

public sealed class TextureSamplingTests
{
    [Fact]
    public void OriginalConstructorDefaultsToOneLevelAndLinearWrap()
    {
        var texture = Corners();
        foreach (var name in new[] { "GenerateMips", "ClampU", "ClampV" })
        {
            var flag = Option(name);
            Assert.Equal(typeof(bool), flag.PropertyType);
            Assert.Equal(false, flag.GetValue(texture));
        }
        var levels = Option("Mips");
        Assert.Equal(typeof(IReadOnlyList<ReadOnlyMemory<byte>>), levels.PropertyType);
        Assert.Empty(Assert.IsAssignableFrom<IReadOnlyList<ReadOnlyMemory<byte>>>(levels.GetValue(texture)));
        var filter = Option("Filter");
        Assert.Equal("Pwmv.Core.Contracts.TextureFilter", filter.PropertyType.FullName);
        Assert.Equal("Linear", filter.GetValue(texture)?.ToString());
        foreach (var name in new[] { "Point", "Linear", "Trilinear", "Anisotropic" })
            Assert.Contains(name, Enum.GetNames(filter.PropertyType));
    }

    [Fact]
    public void LegacyLinearWrapBlendsTexelsAndRepeatsOnBothAxes()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var texture = Corners();
        var image = renderer.Draw(Shot(Panel(texture, -1, new(-.25f, 1.25f)),
            Panel(texture, 1, new(.375f, .25f))));
        image.Expect(48, 48, 0x00ff00);
        image.Expect(80, 48, 0xe18900); // linear RGB (.75, .25, 0)
    }

    [Fact]
    public void PointAndLinearCanAlternateOnTheSameTextureData()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var texture = Corners();
        var point = Filter(texture, "Point");
        var linear = Filter(texture, "Linear");
        Vector2 uv = new(.375f, .25f);
        var image = renderer.Draw(Shot(Panel(point, -2, uv), Panel(linear, 0, uv), Panel(point, 2, uv)));
        image.Expect(32, 48, 0xff0000);
        image.Expect(64, 48, 0xe18900);
        image.Expect(96, 48, 0xff0000);
    }

    [Fact]
    public void ClampAxesAreIndependentAndSamplerStateIsPerTexture()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var texture = Corners();
        var u = Flag(texture, "ClampU");
        var v = Flag(texture, "ClampV");
        Vector2 uv = new(-.25f, 1.25f);
        var image = renderer.Draw(Shot(Panel(u, -3, uv), Panel(v, -1, uv),
            Panel(Flag(u, "ClampV"), 1, uv), Panel(texture, 3, uv)));
        image.Expect(16, 48, 0xff0000);
        image.Expect(48, 48, 0xffffff);
        image.Expect(80, 48, 0x0000ff);
        image.Expect(112, 48, 0x00ff00);
    }

    [Fact]
    public void SuppliedLevelsHalveOddDimensionsAndStopAtOne()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        // 7x3 -> 3x1 -> 1x1. Mid-gray also checks that the SRGB view covers all mips.
        Texture texture = new(7, 3, Solid(21, 255, 0, 0), true);
        var levels = WithMips(texture, Solid(3, 0, 128, 0), Solid(1, 0, 0, 255));
        var point = Filter(levels, "Point");
        Sample(renderer, point, 1).Expect(64, 48, 0xff0000);
        Sample(renderer, point, 2).Expect(64, 48, 0x008000);
        Sample(renderer, point, 4).Expect(64, 48, 0x0000ff);
        Sample(renderer, point, 16).Expect(64, 48, 0x0000ff);
    }

    [Fact]
    public void LinearSelectsOneMipWhileTrilinearInterpolatesBetweenLevels()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        Texture texture = new(2, 2, Solid(4, 255, 0, 0), false);
        var levels = WithMips(texture, Solid(1, 0, 255, 0));
        // Bilinear sampling uses the nearest mip at LOD .25 and .75.
        var linear = Filter(levels, "Linear");
        Sample(renderer, linear, MathF.Pow(2, .25f)).Expect(64, 48, 0xff0000);
        Sample(renderer, linear, MathF.Pow(2, .75f)).Expect(64, 48, 0x00ff00);

        var trilinear = Filter(levels, "Trilinear");
        Sample(renderer, trilinear, 1).Expect(64, 48, 0xff0000);
        // LOD log2(sqrt(2)) = .5.
        Sample(renderer, trilinear, MathF.Sqrt(2)).Expect(64, 48, 0xbcbc00, 5);
        Sample(renderer, trilinear, 2).Expect(64, 48, 0x00ff00);
    }

    [Fact]
    public void AnisotropicPreservesDetailAlongTheNarrowFootprintAxis()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        Texture texture = new(8, 8, Solid(64, 255, 0, 0), false);
        var levels = WithMips(texture, Solid(16, 255, 0, 0), Solid(4, 0, 0, 255), Solid(1, 0, 0, 255));
        // A 4 x 0.5 footprint reaches blue LOD 2 with isotropic filtering.
        Sample(renderer, Filter(levels, "Trilinear"), 4, .5f).Expect(64, 48, 0x0000ff);
        var aniso = Filter(levels, "Anisotropic");
        uint color = Sample(renderer, aniso, 4, .5f).Rgb(64, 48);
        Assert.True((color >> 16) > (color & 255), $"Expected finer red levels, got #{color:X6}");
        Sample(renderer, aniso, 4).Expect(64, 48, 0x0000ff);
    }

    [Fact]
    public void GeneratedMipChainAveragesTheCheckerAndSupportsFractionalLod()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var data = new byte[8 * 8 * 4];
        for (int i = 0; i < 64; i++)
        {
            if ((i % 8 + i / 8) % 2 == 1) Array.Fill(data, (byte)255, i * 4, 3);
            data[i * 4 + 3] = 255;
        }
        Texture texture = new(8, 8, data, false);
        Sample(renderer, texture, 8).Expect(64, 48, 0);
        var generated = Filter(Flag(texture, "GenerateMips"), "Trilinear");
        Sample(renderer, generated, 1).Expect(64, 48, 0);
        Sample(renderer, generated, MathF.Sqrt(2)).Expect(64, 48, 0x898989, 5);
        Sample(renderer, generated, 8).Expect(64, 48, 0xbcbcbc);
    }

    [Fact]
    public void GeneratedMipChainReachesTheSingleTexelLevel()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        // Only the top-left quarter is white. At LOD 2 the four texels
        // are still distinct. LOD 3 must give the same .25 everywhere.
        var data = Solid(64, 0, 0, 0);
        for (int row = 0; row < 4; row++) Array.Fill(data, (byte)255, row * 32, 16);
        Texture texture = new(8, 8, data, false);
        var generated = Filter(Flag(texture, "GenerateMips"), "Trilinear");
        var image = Sample(renderer, generated, 8);
        image.Expect(64, 48, 0x898989);
    }

    [Theory]
    [InlineData(7, 3, 11)] // Short 3x1 row.
    [InlineData(7, 3, 16)] // Width rounded up instead of down.
    [InlineData(1, 4, 8, 3)] // Invalid final level after a valid 1x2 level.
    [InlineData(2, 2, 4, 4)] // Extra level beyond 1x1.
    public void InvalidMipDataReportsRenderFailureAndLeavesRendererUsable(int width, int height,
        params int[] lengths)
    {
        using var renderer = new SceneRenderer(useWarp: true);
        Texture texture = new(width, height, Solid(width * height, 255, 0, 0), false);
        var invalid = WithMips(texture, lengths.Select(n => new ReadOnlyMemory<byte>(new byte[n])).ToArray());
        var error = Assert.Throws<ViewerException>(() => Sample(renderer, invalid, 1));
        Assert.Equal("render_failed", error.Error.Code);
        Assert.Equal("render", error.Error.Stage);
        Assert.Contains("mip", error.Message, StringComparison.OrdinalIgnoreCase);
        Sample(renderer, texture, 1).Expect(64, 48, 0xff0000);
    }

    private static Texture Corners() => new(2, 2, new byte[]
    {
        255, 0, 0, 255, 0, 255, 0, 255,
        0, 0, 255, 255, 255, 255, 255, 255
    }, false);

    private static byte[] Solid(int count, byte r, byte g, byte b) =>
        Enumerable.Repeat(new byte[] { r, g, b, 255 }, count).SelectMany(pixel => pixel).ToArray();

    private static DrawMesh Panel(Texture texture, float y, Vector2 uv)
    {
        var quad = Quad(Surface(Vector4.One) with { Textures = [texture] }, new(0, y, 0), .75f);
        return quad with { Vertices = quad.Vertices.ToArray().Select(v => v with { Uv = uv }).ToArray() };
    }

    private static Pixels Sample(IRenderer renderer, Texture texture, float du, float? dv = null)
    {
        // The quad covers 64x64 pixels. Anchor pixel (64,48) at texel (0,0)'s
        // center while varying texels per screen pixel to drive implicit LOD.
        var quad = Quad(Surface(Vector4.One) with { Textures = [texture] });
        var size = new Vector2(texture.Width, texture.Height);
        var scale = new Vector2(du, dv ?? du);
        var vertices = quad.Vertices.ToArray().Select(v => v with
        {
            Uv = ((v.Uv * 64 - new Vector2(32.5f)) * scale + new Vector2(.5f)) / size
        }).ToArray();
        return renderer.Draw(Shot(quad with { Vertices = vertices }));
    }

    private static PropertyInfo Option(string name)
    {
        var property = typeof(Texture).GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (property == null) Assert.Fail($"Texture.{name} is missing.");
        Assert.NotNull(property.SetMethod);
        Assert.Contains(typeof(IsExternalInit), property.SetMethod.ReturnParameter.GetRequiredCustomModifiers());
        return property;
    }

    private static Texture Filter(Texture texture, string name)
    {
        var filter = Option("Filter");
        var copy = texture with { };
        filter.SetValue(copy, Enum.Parse(filter.PropertyType, name));
        return copy;
    }

    private static Texture Flag(Texture texture, string name)
    {
        var copy = texture with { };
        Option(name).SetValue(copy, true);
        return copy;
    }

    private static Texture WithMips(Texture texture, params ReadOnlyMemory<byte>[] levels)
    {
        var copy = texture with { };
        Option("Mips").SetValue(copy, levels);
        return copy;
    }
}

using System.Numerics;
using Pwmv.Core.Contracts;
using Pwmv.Core.Rendering;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.E;

public sealed class MaterialTests
{
    [Fact]
    public void StripAndFanUseDifferentDiagonalsAndPixelUvs()
    {
        using var files = new ModelFiles(new GoldFile([new(), new(Fan: true, X: 1)]).Bytes());
        using var scene = files.Load();
        var frame = scene.Evaluate(scene.Initial, default);
        Assert.Equal(2, frame.Meshes.Count);
        for (int i = 0; i < 2; i++)
        {
            var mesh = frame.Meshes[i];
            var corners = mesh.Indices.ToArray().Select(index => mesh.Vertices.Span[index]).ToArray();
            Assert.Equal(6, corners.Length);
            foreach (var corner in corners)
            {
                var position = corner.Position;
                Assert.Equal(i, position.X);
                Assert.Equal(new Vector2((position.Y + 2) / 4, (2 - position.Z) / 4), corner.Uv);
            }
            var shared = corners[..3].Select(v => v.Uv).Intersect(corners[3..].Select(v => v.Uv)).OrderBy(v => v.X);
            Assert.Equal(i == 0 ? new[] { Vector2.UnitY, Vector2.UnitX } : [Vector2.Zero, Vector2.One], shared);
            foreach (var triangle in corners.Chunk(3))
                Assert.True(Vector3.Cross(triangle[1].Position - triangle[0].Position,
                    triangle[2].Position - triangle[0].Position).X > 0);
        }
    }

    [Fact]
    public void BodyAndSkinChoicesAreIndependentAndRetainedFramesStayUnchanged()
    {
        Panel[] choices = [new(0x581712, X: 1), new(0x82cd05, X: 2), new(0x1234bb, X: 3), new(0xa6fbe8, X: 4)];
        using var files = new ModelFiles(new GoldFile(choices, bodyChoices: true).Bytes());
        using var scene = files.Load();
        var catalog = scene.Describe(scene.Initial);
        Assert.Equal(2, catalog.BodyGroups.Count);
        Assert.All(catalog.BodyGroups, group => Assert.Equal(2, group.Models.Count));
        Assert.Equal(2, catalog.Skins.Count);
        var first = scene.Evaluate(scene.Initial, default);
        var next = scene.Evaluate(scene.Initial with
        {
            Bodygroups = new Dictionary<int, int> { [0] = 0, [1] = 1 }, Skin = 1
        }, default);
        Check(next, [1, 4], [0xa6fbe8, 0x581712]);
        Check(first, [1, 3], [0x581712, 0x1234bb]);

        static void Check(SceneFrame frame, float[] x, int[] colors)
        {
            Assert.Equal(x, frame.Meshes.Select(m => m.Vertices.Span[0].Position.X));
            Assert.Equal(colors, frame.Meshes.Select(m =>
            {
                var pixels = Assert.Single(m.Material.Textures).Rgba.Span;
                return (pixels[0] << 16) | (pixels[1] << 8) | pixels[2];
            }));
        }
    }

    [Theory]
    [InlineData(0, 255)]
    [InlineData(0x40, 0)]
    [InlineData(0x60, 0)]
    public void MaskIsPaletteIndex255AndTextureMetadataDescribesTheSameData(int flags, int alpha)
    {
        using var files = new ModelFiles(new GoldFile([new(0x12ab85, flags, Split: true)]).Bytes());
        using var scene = files.Load();
        var frame = scene.Evaluate(scene.Initial, default);
        var material = Assert.Single(frame.Meshes).Material;
        var texture = Assert.Single(material.Textures);
        Assert.Equal((16, 8), (texture.Width, texture.Height));
        Assert.Equal(alpha, texture.Rgba.Span[3]);
        if (alpha != 0) Assert.Equal(new byte[] { 255, 0, 255 }, texture.Rgba.Span[..3].ToArray());
        Assert.Equal(new byte[] { 0x12, 0xab, 0x85, 255 }, texture.Rgba.Span.Slice(8 * 4, 4).ToArray());
        var row = Assert.Single(scene.Inspect("textures", frame, default).Rows);
        Assert.Equal("panel0.bmp", row.Name);
        Assert.Equal(16, row.Fields.GetProperty("width").GetInt32());
        Assert.Equal(8, row.Fields.GetProperty("height").GetInt32());
        Assert.Equal(flags, row.Fields.GetProperty("flags").GetInt32());
        var item = Assert.Single(scene.Inspect("materials", frame, default).Rows);
        Assert.Equal(material.Name, item.Name);
        Assert.False(string.IsNullOrWhiteSpace(material.Program));
        Assert.Equal(material.Program, item.Fields.GetProperty("program").GetString());
    }

    // Horizontal FOV 90, distance 8, 128 pixels. At x=0 each model unit spans 8 pixels.
    private static Pixels Render(Panel[] panels, double yaw = 0, Lighting? light = null)
    {
        using var files = new ModelFiles(new GoldFile(panels).Bytes());
        using var scene = files.Load();
        var frame = scene.Evaluate(scene.Initial, default);
        using var renderer = new SceneRenderer(useWarp: true);
        return renderer.Render(new(frame, new(Vector3.Zero, 8, yaw, 0, 0, 90), 0, new(128, 128), light), default);
    }

    [Theory]
    [InlineData(0x40)]
    [InlineData(0x60)]
    public void WarpCutsHolesAndPreservesAdditiveOnSurvivingTexels(int flags)
    {
        var image = Render([new(0x0000b0, Half: 4), new(0x00ad00, flags, X: 1, Fan: true, Split: true)]);
        Channels(image, 54, "B");
        Channels(image, 74, flags == 0x40 ? "G" : "GB");
        Channels(image, 94, "B");
        image.Expect(0, 0, 0);
    }

    [Fact]
    public void WarpKeepsMeshSubmissionOrderTestsDepthAndDoesNotWriteAdditiveDepth()
    {
        Panel back = new(0x000080, Half: 5), post = new(0xb0b0b0, X: 3, Half: 1);
        Panel red = new(0xbf0000, 0x20, X: 2, Half: 3), green = new(0x00af00, 0x20, X: 1, Half: 3);
        var nearFirst = Render([back, post, red, green]);
        var farFirst = Render([back, post, green, red]);
        var backLast = Render([red, green, back, post]);
        Channels(nearFirst, 84, "RGB");
        farFirst.Expect(84, 64, nearFirst.Rgb(84, 64));
        Channels(backLast, 84, "B");
        var postOnly = Render([post]);
        Channels(postOnly, 64, "RGB");
        nearFirst.Expect(64, 64, postOnly.Rgb(64, 64));
    }

    [Fact]
    public void WarpMatchesHl25NormalFlatShadeAndFullBrightRelationships()
    {
        // pwnorm: ordinary and 0x04 rows match. FlatShade is constant across the row.
        Lighting light = new(Enumerable.Repeat(new Vector3(.1f), 6).ToArray(), Vector3.UnitZ, new(.8f));
        int[] Row(int flags)
        {
            var image = Render([new(Flags: flags, Y: -5, Normal: -Vector3.UnitZ),
                new(Flags: flags, Normal: Vector3.UnitX), new(Flags: flags, Y: 5, Normal: Vector3.UnitZ)], light: light);
            return new[] { 24, 64, 104 }.Select(x => (int)(image.Rgb(x, 64) & 255)).ToArray();
        }
        var ordinary = Row(0);
        var flat = Row(1);
        var fullBright = Row(4);
        Assert.True(ordinary[2] > ordinary[1] + 5 && ordinary[1] > ordinary[0] + 5,
            $"Expected +Z brighter than +X brighter than -Z, got {string.Join(',', ordinary)} (-Z,+X,+Z).");
        Assert.InRange(flat.Max() - flat.Min(), 0, 2);
        Assert.InRange(flat[0], ordinary[0] + 1, ordinary[2] - 1);
        for (int i = 0; i < 3; i++) Assert.InRange(Math.Abs(ordinary[i] - fullBright[i]), 0, 2);
    }

    [Fact]
    public void WarpChromeCoordinatesMoveWithViewWhileOrdinaryUvsStayOnThePanel()
    {
        // Every vertex has the same normal. With opposite yaw, the reflected horizontal
        // coordinate crosses the 64x64 split. Ordinary UVs stay on the same side.
        Panel plain = new(0x00cc00, Flags: 1, Half: 3, Split: true);
        var chrome = plain with { Flags = 3 };
        int Side(Panel panel, int yaw)
        {
            uint color = Render([panel], yaw).Rgb(58, 64);
            int difference = (int)(color >> 16) - (int)((color >> 8) & 255);
            Assert.True(Math.Abs(difference) > 25, $"Indistinct split, RGB #{color:X6}");
            return Math.Sign(difference);
        }
        Assert.Equal(1, Side(plain, -35));
        Assert.Equal(1, Side(plain, 35));
        Assert.NotEqual(Side(chrome, -35), Side(chrome, 35));
    }

    internal static void Channels(Pixels image, int x, string active)
    {
        var rgb = image.Rgb(x, 64);
        for (int i = 0; i < 3; i++)
        {
            int value = (int)((rgb >> (16 - i * 8)) & 255);
            Assert.True(active.Contains("RGB"[i]) ? value > 20 : value <= 3,
                $"Expected {active} at ({x},64), got #{rgb:X6}");
        }
    }
}

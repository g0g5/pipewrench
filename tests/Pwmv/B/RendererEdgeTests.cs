using System.Numerics;
using Pwmv.Core.Contracts;
using Pwmv.Core.Rendering;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.B;

public sealed class RendererEdgeTests
{
    [Fact]
    public void FitUsesReferencedVerticesAndRejectsAnEmptyInitialFrame()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var quad = Quad(Surface(Red));
        var shot = Shot(quad);
        var withUnused = Shot(quad with
        {
            Vertices = quad.Vertices.ToArray().Append(Point(new(200, 300, 400), 0, 0)).ToArray()
        });
        Assert.Equal(renderer.Fit(shot.Frame, shot.Size), renderer.Fit(withUnused.Frame, shot.Size));
        Assert.Throws<ViewerException>(() => renderer.Fit(Shot().Frame, shot.Size));
    }

    [Fact]
    public void InvalidInputsAndUnavailableOverlaysDoNotAffectNextDraw()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var quad = Quad(Surface(Red));
        var request = Shot(quad);
        foreach (var invalid in new[]
        {
            quad.Material with { Program = "not-embedded" },
            quad.Material with { Constants = new byte[15] },
            quad.Material with { Constants = new byte[65552] },
            quad.Material with { Textures = [new(2, 1, new byte[4], true)] },
            quad.Material with { AlphaCutoff = float.NaN }
        })
        {
            var bad = Shot(quad, quad with { Material = invalid });
            var error = Assert.Throws<ViewerException>(() => renderer.Render(bad, default));
            Assert.Equal("render_failed", error.Error.Code);
        }

        Assert.Throws<ViewerException>(() => renderer.Render(request with { Camera = Front with { Fov = 180 } }, default));
        var overlay = request.Frame.State with { Overlay = ["wireframe", "hitboxes"] };
        var unavailable = Assert.Throws<ViewerException>(() => renderer.Render(request with
        {
            Frame = request.Frame with { State = overlay }
        }, default));
        Assert.Equal("unsupported_feature", unavailable.Error.Code);
        Assert.Equal("model_missing", unavailable.Error.Reason);
        Assert.Contains("hitboxes", unavailable.Message);
        renderer.Draw(request).Expect(64, 48, 0xff0000);
    }

    [Fact]
    public void NegativeAmbientFaceIsSelectedAndTextureDoesNotLeakAcrossDraws()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var surface = Surface(Vector4.One, "lit");
        var left = Quad(surface with { Textures = [new(1, 1, new byte[] { 255, 0, 0, 255 }, false)] },
            new(0, -1, 0), .75f);
        var right = Quad(surface, new(0, 1, 0), .75f);
        var normals = right.Vertices.ToArray().Select(v => v with { Normal = -Vector3.UnitZ }).ToArray();
        var light = new Vector3[6];
        light[0] = Vector3.One;
        light[5] = Vector3.UnitY;
        var image = renderer.Draw(Shot(left, right with { Vertices = normals }) with
        {
            Light = new(light, Vector3.Zero, Vector3.Zero)
        });
        image.Expect(48, 48, 0xff0000);
        image.Expect(80, 48, 0x00ff00);
    }

    [Fact]
    public void TransparentLayersWithinOneMeshSortAroundAnotherMesh()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var glass = Surface(new(1, 0, 0, .5f)) with { Blend = BlendMode.Alpha };
        var near = Quad(glass, Vector3.UnitX);
        var far = Quad(glass, -Vector3.UnitX);
        var mid = Quad(glass with { Tint = new(0, 0, 1, .5f) });
        var combined = new DrawMesh(near.Vertices.ToArray().Concat(far.Vertices.ToArray()).ToArray(),
            new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 }, glass);
        // Linear red .625, blue .25, rendered over black.
        var image = renderer.Draw(Shot(combined, mid) with { Background = 0 });
        image.Expect(64, 48, 0xcf0089);
        Assert.Equal(255, image.Rgba.Span[(48 * image.Size.Width + 64) * 4 + 3]);
    }

    [Fact]
    public void AdditiveUsesSourceOpacityAndKeepsTheBackgroundOpaque()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var glow = Surface(new(0, 1, 0, .25f)) with { Blend = BlendMode.Additive };
        var image = renderer.Draw(Shot(Quad(glow)) with { Background = 0 });
        image.Expect(64, 48, 0x008900);
        Assert.Equal(255, image.Rgba.Span[(48 * image.Size.Width + 64) * 4 + 3]);
    }

    [Fact]
    public void SheetRejectsExcessDimensionsAndCellCountsBeforeCopying()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        Pixels pixel = new(new(1, 1), new byte[4]);
        var tooMany = Enumerable.Repeat(pixel, renderer.Limits.MaxCells + 1).ToArray();
        Assert.Throws<ViewerException>(() => renderer.Compose(tooMany, 1, 0, default));
        var width = renderer.Limits.Image.Width;
        Pixels row = new(new(width, 1), new byte[width * 4]);
        var columns = renderer.Limits.Sheet.Width / width + 1;
        Assert.Throws<ViewerException>(() =>
            renderer.Compose(Enumerable.Repeat(row, columns).ToArray(), columns, 0, default));
    }

    [Fact]
    public void CancellationDuringEncodingLeavesStreamOpenAndStopsBeforeEndChunk()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        using var source = new CancellationTokenSource();
        using var output = new CancelOnFirstChunk(source);
        var bytes = new byte[512 * 512 * 4];
        new Random(42).NextBytes(bytes);
        var image = new Pixels(new(512, 512), bytes);
        Assert.ThrowsAny<OperationCanceledException>(() => renderer.EncodePng(image, output, source.Token));
        Assert.True(output.CanWrite);
        Assert.InRange(output.Length, 65536, bytes.Length - 1);
    }

    private sealed class CancelOnFirstChunk(CancellationTokenSource source) : MemoryStream
    {
        public override void Write(ReadOnlySpan<byte> buffer)
        {
            base.Write(buffer);
            if (buffer.Length >= 65536) source.Cancel();
        }
    }
}

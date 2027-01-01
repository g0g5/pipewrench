using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Pwmv.Core.Contracts;
using Pwmv.Core.Rendering;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.B;

public sealed class IntegerPixelCenterTests
{
    [Theory]
    [InlineData(624, 401, 65, false)]
    [InlineData(624, 401, 65, true)]
    [InlineData(65, 112, 90, false)]
    [InlineData(65, 112, 90, true)]
    public void SubpixelCoverageSwitchesAtBothDepthsBeforeRasterization(
        int width, int height, int fov, bool integer)
    {
        using var renderer = new SceneRenderer(useWarp: true);
        // Place two tiny quads at each depth. One covers an integer center,
        // the other a half-integer center. A shifted bitmap cannot recover
        // geometry which never covered a sample in the original frame.
        float focal = width / (2 * MathF.Tan(fov * MathF.PI / 360));
        DrawMesh Dot(float x, float y, float depth, Vector4 color)
        {
            float unit = depth / focal;
            Vector3 center = new(4 - depth, (x - width / 2f) * unit, (height / 2f - y) * unit);
            return Quad(Surface(color), center, unit / 16);
        }

        var shot = Shot(Dot(10, 8, 2, Red), Dot(20.5f, 8.5f, 2, Blue),
            Dot(width - 10, height - 8, 8, Green), Dot(width - 20.5f, height - 8.5f, 8, Blue))
            with { Size = new(width, height), Camera = Front with { Fov = fov } };
        var image = renderer.Draw(integer ? IntegerCenters(shot) : shot);
        image.Expect(10, 8, integer ? 0xff0000u : Background);
        image.Expect(width - 10, height - 8, integer ? 0x00ff00u : Background);
        image.Expect(20, 8, integer ? Background : 0x0000ffu);
        image.Expect(width - 21, height - 9, integer ? Background : 0x0000ffu);
        int covered = 0;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            if (image.Rgb(x, y) != Background) covered++;
        Assert.Equal(2, covered);
    }

    [Fact]
    public void TextureCoordinatesMoveHalfAPixelRightAndDownOnlyOnOptInFrames()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        // Four screen pixels across. The texture ramps red to the right
        // and green down. At (64,48) bilinear weights move from .75 to .5.
        Texture ramp = new(2, 2, new byte[]
        {
            0, 0, 0, 255, 255, 0, 0, 255,
            0, 255, 0, 255, 255, 255, 0, 255
        }, false);
        var quad = Quad(Surface(Vector4.One) with { Textures = [ramp] }, half: .125f);
        var vertices = quad.Vertices.ToArray();
        var shot = Shot(quad);
        var original = renderer.Draw(shot);
        original.Expect(64, 48, 0xe1e100, 1);
        var gold = shot with { Frame = shot.Frame with { Order = MeshOrder.Submission, EncodedOutput = true } };
        renderer.Draw(gold).Expect(64, 48, 0xbfbf00, 1);

        var reference = Shot(Quad(quad.Material, new(0, 1f / 32, -1f / 32), .125f));
        renderer.Draw(reference).Expect(64, 48, 0xbcbc00, 1);
        var aligned = IntegerCenters(shot);
        Assert.Equal(renderer.Fit(shot.Frame, shot.Size), renderer.Fit(aligned.Frame, aligned.Size));
        renderer.Draw(aligned).Expect(64, 48, 0xbcbc00, 1);
        Assert.Equal(vertices, quad.Vertices.ToArray());
        Assert.Equal(original.Rgba.ToArray(), renderer.Draw(shot).Rgba.ToArray());
        renderer.Draw(gold).Expect(64, 48, 0xbfbf00, 1);
    }

    [Theory]
    [InlineData("bones", 90)]
    [InlineData("attachments", 90)]
    [InlineData("attachments", 170)]
    [InlineData("hitboxes", 90)]
    [InlineData("wireframe", 90)]
    public void OverlaysMatchAnOffsetMarkerWithoutChangingLineWidth(string overlay, int fov)
    {
        using var renderer = new SceneRenderer(useWarp: true);
        // Compare with a marker independently positioned at the expected
        // screen location. The wide lens makes changes in axis length visible.
        ImageSize size = new(32, 24);
        float focal = size.Width / (2 * MathF.Tan(fov * MathF.PI / 360));
        float unit = (float)Front.Distance / focal;
        RenderRequest Marker(float offset, bool lines = true)
        {
            Vector3 center = new(0, (-5.375f + offset) * unit, (-3.625f - offset) * unit);
            var transform = Matrix4x4.CreateTranslation(center);
            Bone bone = new(0, "root", null, transform);
            // Each point needs a Y/Z offset of ±offset * (distance - X) / focal.
            // The translation covers the origin. Shear the X basis for the
            // depth change along the red axis, including its clipped segment.
            var axes = transform;
            axes.M12 = -offset / focal;
            axes.M13 = offset / focal;
            Attachment attachment = new(0, "tip", 0, axes);
            Vector3 radius = new(0, 4 * unit, 4 * unit);
            Hitbox box = new(0, 0, null, 0, -radius, radius);
            var shot = Shot(Quad(Surface(Red), center, 5 * unit));
            return shot with
            {
                Size = size,
                Camera = Front with { Fov = fov },
                Frame = shot.Frame with
                {
                    Pose = new([bone], [attachment], [box], []),
                    State = shot.Frame.State with { Overlay = lines ? [overlay] : [] }
                }
            };
        }

        // Both positions have identical filled coverage, so any difference
        // in the reference images comes from the overlay itself.
        var fill = renderer.Draw(Marker(0, false));
        Assert.Equal(fill.Rgba.ToArray(), renderer.Draw(Marker(.5f, false)).Rgba.ToArray());
        var original = Marker(0);
        var reference = renderer.Draw(Marker(.5f));
        var baseline = renderer.Draw(original);
        Assert.False(reference.Rgba.Span.SequenceEqual(baseline.Rgba.Span), $"Insensitive {overlay} fixture");
        var shifted = renderer.Draw(IntegerCenters(original));
        Assert.Equal(reference.Rgba.ToArray(), shifted.Rgba.ToArray());
    }

    private static RenderRequest IntegerCenters(RenderRequest request)
    {
        var flag = typeof(SceneFrame).GetProperty("IntegerPixelCenters",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (flag == null) Assert.Fail("SceneFrame.IntegerPixelCenters is missing.");
        Assert.Equal(typeof(bool), flag.PropertyType);
        Assert.Equal(false, flag.GetValue(request.Frame));
        Assert.NotNull(flag.SetMethod);
        Assert.Contains(typeof(IsExternalInit), flag.SetMethod.ReturnParameter.GetRequiredCustomModifiers());
        var frame = request.Frame with { };
        flag.SetValue(frame, true);
        return request with { Frame = frame };
    }
}

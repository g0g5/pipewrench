using System.Numerics;
using Pwmv.Core.Contracts;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.B;

public sealed class MaterialTests
{
    [Fact]
    public void CrossingSurfacesUsePerPixelDepthInBothSubmissionOrders()
    {
        using var renderer = Warp();
        var red = Quad(Surface(Red));
        red = red with
        {
            Vertices = red.Vertices.ToArray().Select(v =>
                v with { Position = v.Position - Vector3.UnitX * v.Position.Y / 2 }).ToArray()
        };
        var blue = Quad(Surface(Blue));
        foreach (var request in new[] { Shot(red, blue), Shot(blue, red) })
        {
            var image = renderer.Draw(request);
            image.Expect(48, 48, 0xff0000);
            image.Expect(80, 48, 0x0000ff);
        }
    }

    [Fact]
    public void BackFacesRequireDoubleSidedMaterial()
    {
        using var renderer = Warp();
        var left = Quad(Surface(Red), new(0, -1, 0), .75f);
        var right = Quad(Surface(Green), new(0, 1, 0), .75f) with
        {
            Indices = new[] { 2, 1, 0, 3, 2, 0 }
        };
        var culled = renderer.Draw(Shot(left, right));
        culled.Expect(48, 48, 0xff0000);
        culled.Expect(80, 48, Background);
        var both = renderer.Draw(Shot(left, right with { Material = right.Material with { DoubleSided = true } }));
        both.Expect(80, 48, 0x00ff00);
        culled.Expect(80, 48, Background); // Earlier readbacks remain caller-owned.
    }

    [Fact]
    public void VertexColorInterpolatesInLinearSpaceAndMultipliesTint()
    {
        using var renderer = Warp();
        var quad = Quad(Surface(new(.5f, 1, 1, 1)));
        var vertices = quad.Vertices.ToArray().Select(v => v with { Color = v.Uv.X == 0 ? Red : Green }).ToArray();
        var image = renderer.Draw(Shot(quad with { Vertices = vertices }));
        // At quarter width, linear RGB is approximately (.375, .25, 0).
        image.Expect(48, 48, 0xa58900, 5);
        image.Expect(80, 48, 0x63e100, 5);
    }

    [Fact]
    public void TextureSrgbFlagControlsDecodingAndUntexturedModeIgnoresAlbedo()
    {
        using var renderer = Warp();
        Texture tex = new(1, 1, new byte[] { 128, 0, 0, 255 }, true);
        var left = Quad(Surface(Vector4.One) with { Textures = [tex] }, new(0, -1, 0), .75f);
        var right = Quad(Surface(Vector4.One) with { Textures = [tex with { Srgb = false }] }, new(0, 1, 0), .75f);
        var shot = Shot(left, right);
        var image = renderer.Draw(shot);
        image.Expect(48, 48, 0x800000);
        image.Expect(80, 48, 0xbc0000);

        var plain = renderer.Draw(shot with
        {
            Frame = shot.Frame with { State = shot.Frame.State with { Mode = "untextured" } },
            Light = new(Enumerable.Repeat(Vector3.One, 6).ToArray(), Vector3.UnitX, Vector3.Zero)
        });
        uint color = plain.Rgb(48, 48);
        Assert.True((color & 255) > 20);
        uint gray = (color & 255) * 0x010101;
        plain.Expect(48, 48, gray);
        plain.Expect(80, 48, gray);
    }

    [Fact]
    public void OpposingNormalsExchangeBrightnessWhenTheLightReverses()
    {
        using var renderer = Warp();
        var material = Surface(Vector4.One, "lit");
        var left = Quad(material, new(0, -1, 0), .75f);
        var right = Quad(material, new(0, 1, 0), .75f);
        var flipped = right.Vertices.ToArray().Select(v => v with { Normal = -Vector3.UnitX }).ToArray();
        var request = Shot(left, right with { Vertices = flipped });
        int Contrast(Vector3 direction)
        {
            var pixels = renderer.Draw(request with { Light = new(new Vector3[6], direction, Vector3.One) });
            return (int)(pixels.Rgb(48, 48) & 255) - (int)(pixels.Rgb(80, 48) & 255);
        }
        int first = Contrast(Vector3.UnitX);
        int second = Contrast(-Vector3.UnitX);
        Assert.True(Math.Abs(first) > 40 && Math.Abs(second) > 40 && Math.Sign(first) != Math.Sign(second),
            $"Expected opposite brightness differences, got {first} and {second}");
    }

    [Fact]
    public void MaskedTexelsLeaveTheSurfaceBehindThemVisible()
    {
        using var renderer = Warp();
        Texture mask = new(2, 1, new byte[] { 255, 0, 0, 64, 255, 0, 0, 192 }, true);
        var cutout = Surface(Vector4.One) with { Blend = BlendMode.Masked, Textures = [mask] };
        var image = renderer.Draw(Shot(Quad(cutout), Quad(Surface(Blue), -Vector3.UnitX)));
        image.Expect(48, 48, 0x0000ff);
        image.Expect(80, 48, 0xff0000);
    }

    [Fact]
    public void AlphaBlendsOverOpaqueButCannotShowThroughANearerSurface()
    {
        using var renderer = Warp();
        var glass = Surface(new(1, 0, 0, .5f)) with { Blend = BlendMode.Alpha };
        var image = renderer.Draw(Shot(Quad(glass), Quad(Surface(Blue), -Vector3.UnitX),
            Quad(Surface(Green), new(1, .75f, 0), .5f)));
        // Until the reference blend space is confirmed, allow both sRGB
        // (~128) and linear (~188) half-intensity results.
        uint mixed = image.Rgb(48, 48);
        Assert.InRange(mixed >> 16, 120u, 195u);
        Assert.InRange(mixed & 255, 120u, 195u);
        Assert.InRange((mixed >> 8) & 255, 0u, 3u);
        image.Expect(80, 48, 0x00ff00);
    }

    [Fact]
    public void NearerAlphaLayerDominatesInEitherSubmissionOrder()
    {
        using var renderer = Warp();
        var red = Quad(Surface(new(1, 0, 0, .5f)) with { Blend = BlendMode.Alpha });
        var blue = Quad(Surface(new(0, 0, 1, .5f)) with { Blend = BlendMode.Alpha }, -Vector3.UnitX);
        foreach (var request in new[] { Shot(red, blue), Shot(blue, red) })
        {
            uint color = renderer.Draw(request with { Background = 0 }).Rgb(64, 48);
            uint near = color >> 16;
            uint far = color & 255;
            Assert.True(far > 40 && near > far + 25, $"Expected red over blue, got #{color:X6}");
        }
    }

    [Fact]
    public void AdditiveSurfacesContributeBothColors()
    {
        using var renderer = Warp();
        var near = Quad(Surface(Red) with { Blend = BlendMode.Additive });
        var far = Quad(Surface(Blue) with { Blend = BlendMode.Additive }, -Vector3.UnitX);
        var image = renderer.Draw(Shot(near, far) with { Background = 0 });
        image.Expect(64, 48, 0xff00ff);
    }
}

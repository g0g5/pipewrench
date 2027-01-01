using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Pwmv.Core.Contracts;
using Pwmv.Core.Rendering;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.B;

public sealed class EncodedOutputTests
{
    [Fact]
    public void TexturedFramesCanWriteEncodedValuesWithoutASecondSrgbConversion()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        // Unlit passes these values through exactly like a shader producing encoded RGB.
        var request = Shot(Quad(Surface(new(.25f, .5f, .75f, 1))));
        var standard = renderer.Draw(request);
        standard.Expect(64, 48, 0x89bce1, 1);
        var encoded = renderer.Draw(Encoded(request));
        encoded.Expect(64, 48, 0x4080bf, 1);
        encoded.Expect(0, 0, Background, 0);
        Assert.Equal(standard.Rgba.ToArray(), renderer.Draw(request).Rgba.ToArray());
    }

    [Theory]
    [InlineData(false, false, 0x8b6c73)]
    [InlineData(false, true, 0x8d7590)]
    [InlineData(true, false, 0x504050)]
    [InlineData(true, true, 0x606090)]
    public void BlendingUsesTheSelectedColorSpaceAndKeepsTheClearColor(
        bool encoded, bool additive, int expected)
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var material = Surface(new(.5f, .25f, .125f, .5f)) with
        {
            Blend = additive ? BlendMode.Additive : BlendMode.Alpha
        };
        var request = Shot(Quad(material)) with { Background = 0x204080 };
        // Encoded output blends (128,64,32) at half opacity over (32,64,128).
        // Standard output first decodes the background and encodes the result.
        foreach (var order in new[] { MeshOrder.DepthSorted, MeshOrder.Submission })
        {
            var shot = request with { Frame = request.Frame with { Order = order } };
            var image = renderer.Draw(encoded ? Encoded(shot) : shot);
            image.Expect(64, 48, (uint)expected, 2);
            image.Expect(1, 1, request.Background, 0);
            Assert.Equal(255, image.Rgba.Span[(48 * image.Size.Width + 64) * 4 + 3]);
        }
    }

    [Theory]
    [InlineData("wireframe")]
    [InlineData("untextured")]
    public void NonTexturedModesKeepTheirOriginalOutput(string mode)
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var shot = Shot(Quad(Surface(Red)));
        var request = shot with
        {
            Frame = shot.Frame with { State = shot.Frame.State with { Mode = mode } },
            Light = new(Enumerable.Repeat(new Vector3(.25f), 6).ToArray(), Vector3.UnitX, Vector3.Zero)
        };
        var standard = renderer.Draw(request);
        if (mode == "untextured") standard.Expect(64, 48, 0x898989, 1);
        var encoded = renderer.Draw(Encoded(request));
        Assert.Equal(standard.Rgba.ToArray(), encoded.Rgba.ToArray());
    }

    [Theory]
    [InlineData("wireframe")]
    [InlineData("bones")]
    public void OverlayColorsRemainSrgbOverEncodedGeometry(string overlay)
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var shot = Shot(Quad(Surface(new(.25f, .5f, .75f, 1))));
        Bone bone = new(0, "marker", null, Matrix4x4.CreateTranslation(0, -1, 0));
        var request = shot with
        {
            Frame = shot.Frame with
            {
                State = shot.Frame.State with { Overlay = [overlay] },
                Pose = new([bone], [], [], [])
            }
        };
        var plain = renderer.Draw(shot);
        var standard = renderer.Draw(request);
        var lines = new List<(int X, int Y)>();
        for (int y = 0; y < shot.Size.Height; y++)
        for (int x = 0; x < shot.Size.Width; x++)
            if (plain.Rgb(x, y) != standard.Rgb(x, y)) lines.Add((x, y));
        Assert.True(lines.Count > 5, $"Expected visible {overlay} markers.");

        var encoded = renderer.Draw(Encoded(request));
        encoded.Expect(80, 48, 0x4080bf, 1);
        foreach (var (x, y) in lines)
            encoded.Expect(x, y, standard.Rgb(x, y), 1);
    }

    private static RenderRequest Encoded(RenderRequest request)
    {
        var flag = typeof(SceneFrame).GetProperty("EncodedOutput",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (flag == null) Assert.Fail("SceneFrame.EncodedOutput is missing.");
        Assert.Equal(typeof(bool), flag.PropertyType);
        Assert.Equal(false, flag.GetValue(request.Frame));
        Assert.NotNull(flag.SetMethod);
        Assert.Contains(typeof(IsExternalInit), flag.SetMethod.ReturnParameter.GetRequiredCustomModifiers());
        var frame = request.Frame with { };
        flag.SetValue(frame, true);
        return request with { Frame = frame };
    }
}

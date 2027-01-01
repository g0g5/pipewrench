using System.Numerics;
using System.Reflection;
using Pwmv.Core.Contracts;
using Pwmv.Core.Rendering;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.B;

public sealed class MeshOrderTests
{
    [Fact]
    public void FramesDefaultToDepthSorted()
    {
        var order = OrderProperty();
        Assert.Equal("DepthSorted", order.GetValue(Shot().Frame)?.ToString());
        Assert.Contains("Submission", Enum.GetNames(order.PropertyType));
    }

    [Theory]
    [InlineData(null, 0xff00ff)]
    [InlineData("DepthSorted", 0xff00ff)]
    [InlineData("Submission", 0x0000ff)]
    public void LaterBackgroundOverwritesGlowOnlyInSubmissionOrder(string? order, int glowFirst)
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var glow = Quad(Surface(Red) with { Blend = BlendMode.Additive });
        var background = Quad(Surface(Blue), -Vector3.UnitX);

        // HL25 pworder. The nearer glow must not write depth, so the more
        // distant opaque surface can still replace it in submission order.
        renderer.Draw(WithOrder(Shot(glow, background), order)).Expect(64, 48, (uint)glowFirst);
        renderer.Draw(WithOrder(Shot(background, glow), order)).Expect(64, 48, 0xff00ff);
        renderer.Draw(Shot(glow, background)).Expect(64, 48, 0xff00ff);
    }

    [Theory]
    [InlineData(null, 0x8989ff)]
    [InlineData("Submission", 0x0089ff)]
    public void AdditiveMeshesTestDepthAndContributeOnce(string? order, int interleaved)
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var blue = Quad(Surface(Blue), new(-2, 0, 0), 3);
        var blocker = Quad(Surface(new(.25f, .25f, .25f, 1)), Vector3.UnitX, .25f);
        // HL25 pwadd / pwswap. Project the two glows to x=[32,76) and
        // [52,96). A single contribution of .25 linear is 137 sRGB.
        var red = Quad(Surface(new(1, 0, 0, .25f)) with { Blend = BlendMode.Additive },
            new(0, -.625f, 0), 1.375f);
        var green = Quad(Surface(new(0, 1, 0, .25f)) with { Blend = BlendMode.Additive },
            new(-1, .78125f, 0), 1.71875f);

        var first = renderer.Draw(WithOrder(Shot(blue, blocker, red, green), order));
        var swapped = renderer.Draw(WithOrder(Shot(blue, blocker, green, red), order));
        first.Expect(44, 48, 0x8900ff);
        first.Expect(56, 48, 0x8989ff);
        first.Expect(64, 48, 0x898989);
        first.Expect(84, 48, 0x0089ff);
        Assert.Equal(first.Rgba.ToArray(), swapped.Rgba.ToArray());

        // With the background between the two draws only the later glow
        // should survive in submission order.
        renderer.Draw(WithOrder(Shot(red, blue, green), order)).Expect(56, 48, (uint)interleaved);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Submission")]
    public void MaskedHolesExposeTheBackgroundWhileSolidTexelsWriteDepth(string? order)
    {
        using var renderer = new SceneRenderer(useWarp: true);
        // Duplicate each texel so bilinear filtering stays within a solid region.
        Texture mask = new(4, 1, new byte[]
        {
            255, 0, 255, 0, 255, 0, 255, 0, 0, 255, 0, 255, 0, 255, 0, 255
        }, true);
        var cutout = Quad(Surface(Vector4.One) with { Blend = BlendMode.Masked, Textures = [mask] });
        var blue = Quad(Surface(Blue), -Vector3.UnitX);
        foreach (var request in new[] { Shot(cutout, blue), Shot(blue, cutout) })
        {
            var image = renderer.Draw(WithOrder(request, order));
            image.Expect(48, 48, 0x0000ff);
            image.Expect(80, 48, 0x00ff00);
        }
    }

    [Theory]
    [InlineData(null, 0xbc0089)]
    [InlineData("DepthSorted", 0xbc0089)]
    [InlineData("Submission", 0x8900bc)]
    public void SubmissionPreservesTriangleOrderInsideOneMesh(string? order, int expected)
    {
        using var renderer = new SceneRenderer(useWarp: true);
        // Alpha is an order-sensitive probe for the generic renderer.
        // Additive layers alone cannot distinguish triangle permutations.
        var glass = Surface(new(1, 1, 1, .5f)) with { Blend = BlendMode.Alpha };
        var near = Quad(glass, Vector3.UnitX).Vertices.ToArray().Select(v => v with { Color = Red });
        var far = Quad(glass, -Vector3.UnitX).Vertices.ToArray().Select(v => v with { Color = Blue });
        DrawMesh mesh = new(near.Concat(far).ToArray(),
            new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 }, glass);
        var shot = Shot(mesh) with { Background = 0 };
        renderer.Draw(WithOrder(shot, order)).Expect(64, 48, (uint)expected);
    }

    [Theory]
    [InlineData("untextured", false)]
    [InlineData("wireframe", false)]
    [InlineData("textured", true)]
    public void SubmissionKeepsOtherModesAndWireOverlay(string mode, bool overlay)
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var shot = Shot(Quad(Surface(Blue), -Vector3.UnitX),
            Quad(Surface(Red) with { Blend = BlendMode.Additive }));
        var state = shot.Frame.State with { Mode = mode, Overlay = overlay ? ["wireframe"] : [] };
        var request = shot with { Frame = shot.Frame with { State = state } };
        var baseline = renderer.Draw(request);
        var submission = renderer.Draw(WithOrder(request, "Submission"));
        Assert.Equal(baseline.Rgba.ToArray(), submission.Rgba.ToArray());
    }

    // Keep the tests executable before the shared contract is extended.
    private static PropertyInfo OrderProperty()
    {
        var order = typeof(SceneFrame).GetProperty("Order",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (order == null) Assert.Fail("SceneFrame.Order is missing. Expected Pwmv.Core.Contracts.MeshOrder.");
        Assert.True(order.PropertyType.IsEnum);
        Assert.Equal("Pwmv.Core.Contracts.MeshOrder", order.PropertyType.FullName);
        return order;
    }

    private static RenderRequest WithOrder(RenderRequest request, string? value)
    {
        if (value == null) return request;
        var order = OrderProperty();
        var frame = request.Frame with { };
        order.SetValue(frame, Enum.Parse(order.PropertyType, value));
        return request with { Frame = frame };
    }
}

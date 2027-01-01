using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Pwmv.Core.Contracts;
using Pwmv.Core.Rendering;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.B;

public sealed class DefaultLightingTests
{
    // Effective static diffuse lighting fitted from the SP and MP HLMV captures.
    private static readonly Lighting StaticLight =
        new(Enumerable.Repeat(new Vector3(.30f), 6).ToArray(), Vector3.UnitX, Vector3.One);

    [Fact]
    public void ExplicitStaticLightProducesTheExpectedLinearDiffuseFactors()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var shot = NormalChart();
        var image = renderer.Draw(shot with { Light = StaticLight });
        // Half-gray albedo keeps even the front face below saturation.
        // Linear 0.5 * (0.30 + max(N.x, 0)) gives 0.65, 0.15 and 0.45.
        image.Expect(16, 48, 0xd3d3d3, 1);
        for (int x = 32; x <= 96; x += 16) image.Expect(x, 48, 0x6c6c6c, 1);
        image.Expect(112, 48, 0xb3b3b3, 1);

        var reversed = renderer.Draw(shot with { Light = StaticLight with { Direction = -Vector3.UnitX } });
        reversed.Expect(16, 48, 0x6c6c6c, 1);
        reversed.Expect(32, 48, 0xd3d3d3, 1);
    }

    [Fact]
    public void OmittedLightMatchesExplicitStaticLightOnEveryAmbientFace()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var shot = NormalChart();
        var actual = renderer.Draw(shot);
        var expected = renderer.Draw(shot with { Light = StaticLight });
        for (int x = 16; x <= 112; x += 16)
            actual.Expect(x, 48, expected.Rgb(x, 48), 0);
        Assert.Equal(expected.Rgba.ToArray(), actual.Rgba.ToArray());
    }

    [Fact]
    public void FrameDefaultLightIsOptionalAndInitOnly()
    {
        var property = FrameLightProperty();
        Assert.Equal(typeof(Lighting), property.PropertyType);
        Assert.Equal(NullabilityState.Nullable, new NullabilityInfoContext().Create(property).ReadState);
        Assert.Null(property.GetValue(NormalChart().Frame));
        Assert.NotNull(property.SetMethod);
        Assert.Contains(typeof(IsExternalInit), property.SetMethod.ReturnParameter.GetRequiredCustomModifiers());
    }

    [Fact]
    public void FrameLightReplacesTheStaticLightOnlyForThatFrame()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var shot = NormalChart();
        var expected = renderer.Draw(shot with { Light = TopLight });
        // Ambient alone gives .05 linear. The +Z patch gets (.25, .35, .45).
        expected.Expect(16, 48, 0x3f3f3f, 1);
        expected.Expect(80, 48, 0x89a0b3, 1);
        expected.Expect(96, 48, 0x3f3f3f, 1);

        var actual = renderer.Draw(WithTopLight(shot));
        Assert.Equal(expected.Rgba.ToArray(), actual.Rgba.ToArray());
        var fallback = renderer.Draw(shot);
        fallback.Expect(16, 48, 0xd3d3d3, 1);
        fallback.Expect(80, 48, 0x6c6c6c, 1);
    }

    [Fact]
    public void RequestLightOverridesTheFrameWithoutChangingLaterDraws()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        var shot = NormalChart();
        Lighting side = new(new Vector3[6], Vector3.UnitY, Vector3.One);
        var expected = renderer.Draw(shot with { Light = side });
        expected.Expect(16, 48, 0, 1);
        expected.Expect(48, 48, 0xbcbcbc, 1);
        expected.Expect(80, 48, 0, 1);

        var scene = WithTopLight(shot);
        var actual = renderer.Draw(scene with { Light = side });
        Assert.Equal(expected.Rgba.ToArray(), actual.Rgba.ToArray());
        renderer.Draw(scene).Expect(80, 48, 0x89a0b3, 1);
    }

    // Different ambient, color and direction make partial overrides observable.
    private static readonly Lighting TopLight =
        new(Enumerable.Repeat(new Vector3(.1f), 6).ToArray(), Vector3.UnitZ, new(.4f, .6f, .8f));

    private static PropertyInfo FrameLightProperty()
    {
        var property = typeof(SceneFrame).GetProperty("DefaultLight",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (property == null) Assert.Fail("SceneFrame.DefaultLight is missing. Expected Lighting? { get; init; }.");
        return property;
    }

    private static RenderRequest WithTopLight(RenderRequest request)
    {
        var frame = request.Frame with { };
        FrameLightProperty().SetValue(frame, TopLight);
        return request with { Frame = frame };
    }

    private static RenderRequest NormalChart()
    {
        Vector3[] normals =
        [
            Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY,
            Vector3.UnitZ, -Vector3.UnitZ, new(.6f, .8f, 0)
        ];
        var material = Surface(new(.5f, .5f, .5f, 1), "lit");
        return Shot(normals.Select((normal, i) =>
        {
            var quad = Quad(material, new(0, i - 3, 0), .4f);
            var vertices = quad.Vertices.ToArray().Select(v => v with { Normal = normal }).ToArray();
            return quad with { Vertices = vertices };
        }).ToArray());
    }
}

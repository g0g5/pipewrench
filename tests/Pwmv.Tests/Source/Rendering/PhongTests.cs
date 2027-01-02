using System.Numerics;
using Pwmv.Tests.Source.Materials;
using static Pwmv.Tests.Rendering.RenderFixture;
using static Pwmv.Tests.Source.Rendering.SurfaceProbe;

namespace Pwmv.Tests.Source.Rendering;

[Trait("Category", "PwmvWarp")]
public sealed class PhongTests
{
    // Black removes the diffuse term. Flat Fresnel ranges and white highlight
    // tint leave only the angular response, light, boost and selected mask.
    private const string Phong = """
        $phong 1 $bumpmap h/normal $phongboost 1 $phongtint "[1 1 1]" $phongfresnelranges "[1 1 1]"
        """;

    [Theory]
    [InlineData("sdk2013mp", "", 149)]
    [InlineData("sdk2013mp", "$phongexponentfactor 0", 149)]
    [InlineData("sdk2013mp", "$phongexponentfactor 32", 32)]
    [InlineData("sdk2013mp", "$phongexponent 4 $phongexponentfactor 32", 32)]
    [InlineData("sdk2013sp", "$phongexponentfactor 32", 149)]
    [InlineData("sdk2013sp", "$phongexponent 4", 0)]
    public void ExponentRedChannelAndConstantFollowTheSelectedRuntime(string runtime, string options, int scale)
    {
        using var probe = new SurfaceProbe(runtime);
        probe.Image("base", Vtf.Solid(0, 0, 0));
        probe.Image("normal", Vtf.Solid(128, 128, 255));
        probe.Image("exp", Vtf.Solid(128, 0, 255, 0));
        var material = probe.Resolve($"{Phong} $phongexponenttexture h/exp {options}");
        // L=(.96,.28,0), V=(1,0,0). Include the RGBA8 half-step in N,
        // since a small change in the reflection angle matters at exponent 76.
        var light = FrontLight with { Direction = new(.96f, .28f, 0) };
        var n = Vector3.Normalize(new Vector3(255, 1, 1));
        var reflected = Vector3.Reflect(-Vector3.UnitX, n);
        double power = scale == 0 ? 4 : 1 + scale * 128d / 255;
        double highlight = Vector3.Dot(n, light.Direction) * Math.Pow(Vector3.Dot(reflected, light.Direction), power);
        probe.Draw(material, light).Expect(Centre, Centre, Rgb(highlight, highlight, highlight), 5);
        if (runtime == "sdk2013mp") Assert.Empty(material.Warnings);
        else Assert.All(material.Unsupported, key => Assert.Equal("$phongexponentfactor", key));
    }

    [Fact]
    public void SelectingBaseAlphaFlattensTheNormalAndRestoresTheHighlight()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(0, 0, 0, 128));
        probe.Image("normal", Vtf.Solid(255, 128, 128, 0));
        var masked = probe.Resolve(Phong + " $phongexponent 8");
        probe.Draw(masked, FrontLight).Expect(Centre, Centre, 0);
        probe.Check(Phong + " $phongexponent 8 $basemapalphaphongmask 1", FrontLight,
            SourceRenderTests.Lit(0xffffff, 128d / 255));
    }

    [Fact]
    public void NormalAlphaScalesTheHighlightButInvertAffectsOnlyTheReflection()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(0, 0, 0, 0));
        probe.Image("normal", Vtf.Solid(128, 128, 255, 64));
        const string options = Phong + " $phongexponent 4 $envmap env_cubemap $normalmapalphaenvmapmask 1";
        var light = Cube(0, 0, 255) with { Color = Vector3.UnitX };
        probe.Check(options, light, Rgb(64d / 255, 0, 64d / 255));
        probe.Check(options + " $invertphongmask 1", light, Rgb(64d / 255, 0, 191d / 255));
    }

    [Theory]
    [InlineData(0, 0xffffff)]
    [InlineData(255, 0xff0000)]
    public void ExponentGreenWeightsAlbedoTintWhenConstantTintIsZero(byte green, int expected)
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(255, 0, 0));
        probe.Image("normal", Vtf.Solid(128, 128, 255));
        probe.Image("exp", Vtf.Solid(32, green, 0));
        probe.Check("""
            $phong 1 $bumpmap h/normal $phongfresnelranges "[1 1 1]"
            $phongexponenttexture h/exp $phongalbedotint 1 $phongtint "[0 0 0]"
            """, FrontLight, (uint)expected);
    }

    [Fact]
    public void PhongFresnelAttenuatesOnlyTheEnabledReflection()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(0, 0, 0));
        probe.Image("normal", Vtf.Solid(128, 128, 255));
        const string options = """
            $phong 1 $bumpmap h/normal $phongfresnelranges "[.25 .5 1]" $envmap env_cubemap
            """;
        var cube = Cube(255, 0, 0);
        probe.Check(options, cube, 0xff0000);
        probe.Check(options + " $envmapfresnel 1", cube, Rgb(.25, 0, 0));
    }

    [Fact]
    public void PhongWarpColorsOnlyTheSpecularTerm()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(0, 0, 0));
        probe.Image("normal", Vtf.Solid(128, 128, 255));
        probe.Image("ramp", Vtf.Solid(0, 255, 0));
        probe.Check(Phong + " $phongexponent 4 $phongwarptexture h/ramp", FrontLight, 0x00ff00);
    }

    [Theory]
    [InlineData("")]
    [InlineData("$phong 1 $phongboost 0")]
    public void DiffuseWarpUsesUnsquaredHalfLambertAsLookupCoordinate(string path)
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(255, 255, 255));
        probe.Image("normal", Vtf.Solid(128, 128, 255, 0));
        probe.Image("ramp", Vtf.Image([255, 0, 0, 255, 0, 255, 0, 255, 0, 0, 255, 255, 255, 255, 0, 255],
            width: 4, flags: Vtf.Point | Vtf.ClampS));
        // N.L near .25 selects texel 2 at .625. Squaring would select 1.
        var light = FrontLight with { Direction = Vector3.Normalize(new Vector3(1, MathF.Sqrt(15), 0)), Color = new(.25f) };
        probe.Check($"$bumpmap h/normal $halflambert 1 $lightwarptexture h/ramp {path}", light, Rgb(0, 0, .5));
    }

    [Fact]
    public void RimUsesTheExponentMapAlphaAtGrazingAngles()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(0, 0, 0));
        probe.Image("normal", Vtf.Solid(128, 128, 255, 0));
        probe.Image("exp", Vtf.Solid(128, 0, 0, 0));
        const string rim = Phong + " $phongexponenttexture h/exp $rimlight 1 $rimlightboost .5";
        var up = Vector3.UnitZ;
        // Ambient only. The view and the normal are perpendicular at centre,
        // and the upward-facing normal receives the full Fresnel rim term.
        probe.Draw(probe.Resolve(rim + " $rimmask 1"), White, up).Expect(Centre, Centre, 0);
        var unmasked = probe.Resolve(rim + " $rimmask 0");
        probe.Draw(unmasked, White, up).Expect(Centre, Centre, Rgb(.5, .5, .5), 5);
        probe.Draw(unmasked, White).Expect(Centre, Centre, 0);
        Assert.Empty(unmasked.Warnings);
    }

    [Theory]
    [InlineData("sdk2013mp", 0x00ff00)]
    [InlineData("sdk2013sp", 0xff0000)]
    public void OnlyMpUsesTheLightmapInPlaceOfDiffuseLighting(string runtime, int expected)
    {
        using var probe = new SurfaceProbe(runtime);
        probe.Image("base", Vtf.Solid(255, 255, 255));
        probe.Image("baked", Vtf.Solid(0, 128, 0));
        var material = probe.Resolve("$lightmap h/baked");
        probe.Draw(material, FrontLight with { Color = Vector3.UnitX }).Expect(Centre, Centre, (uint)expected);
        if (runtime == "sdk2013mp") Assert.Empty(material.Warnings);
    }
}

using System.Numerics;
using Pwmv.Tests.Source.Materials;
using Pwmv.Core.Contracts;
using static Pwmv.Tests.Rendering.RenderFixture;
using static Pwmv.Tests.Source.Rendering.SurfaceProbe;

namespace Pwmv.Tests.Source.Rendering;

[Trait("Category", "PwmvWarp")]
public sealed class GenericLightingTests
{
    [Fact]
    public void FlatNormalMatchesDefaultLightWhileTurnedNormalSamplesAnotherAmbientFace()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(120, 120, 120));
        probe.Image("flat", Vtf.Solid(128, 128, 255));
        probe.Image("turn", Vtf.Solid(255, 128, 128));
        probe.Draw(probe.Resolve("$bumpmap h/flat"), null).Expect(Centre, Centre, SourceRenderTests.Lit(0x787878, 1.30));
        var light = Dark with { AmbientCube = [Vector3.UnitX, default, Vector3.UnitY, default, Vector3.UnitZ, default] };
        probe.Check("$bumpmap h/turn", light, 0x007800);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(64)]
    [InlineData(255)]
    public void SelfIllumConsumesBaseAlphaInsteadOfClippingOrBlending(byte alpha)
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Image([255, 255, 255, alpha], flags: Vtf.EightBitAlpha));
        const string options = "$selfillum 1 $selfillumtint \"[1 0 0]\" $alphatest 1 $alphatestreference .6";
        probe.Check(options, Dark, Rgb(alpha / 255d, 0, 0));
        Assert.Equal(BlendMode.Opaque, probe.Resolve(options).Blend);
    }

    [Fact]
    public void SelfIllumMaskUsesLinearRgbAndIgnoresItsAlpha()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(255, 255, 255, 0));
        probe.Image("mask", Vtf.Solid(128, 32, 255, 0));
        probe.Check("$selfillum 1 $selfillummask h/mask", Dark, Rgb(128d / 255, 32d / 255, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(16)]
    [InlineData(32)]
    [InlineData(255)]
    public void ReflectionMaskAlphaCanDriveGlowBeyondUnitGain(byte alpha)
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(80, 48, 24));
        probe.Image("mask", Vtf.Image([0, 0, 0, alpha], flags: Vtf.EightBitAlpha));
        probe.Check("$envmap env_cubemap $envmapmask h/mask $selfillum_envmapmask_alpha 1",
            Cube(255, 255, 255), SourceRenderTests.Lit(0x503018, 8d * alpha / 255));
    }

    [Fact]
    public void FresnelGlowUsesVertexNormalEvenWithTiltedBump()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Image([255, 255, 255, 255], flags: Vtf.EightBitAlpha));
        probe.Image("turn", Vtf.Solid(255, 128, 128));
        var material = probe.Resolve("$bumpmap h/turn $selfillum 1 $selfillumfresnel 1 $selfillumfresnelminmaxexp \"[0 1 2]\"");
        probe.Draw(material, Dark).Expect(Centre, Centre, 0xffffff);
        var normal = Vector3.Normalize(new Vector3(1, 0, MathF.Sqrt(3)));
        probe.Draw(material, Dark, normal).Expect(Centre, Centre, Rgb(.25, .25, .25));
        Assert.Empty(material.Warnings);
    }

    [Fact]
    public void IndependentReflectionMaskUsesLinearRgbAndBaseAlphaUsesItsComplement()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(0, 0, 0, 64));
        probe.Image("mask", Vtf.Solid(255, 128, 0, 0));
        var light = Cube(255, 255, 255);
        probe.Check("$envmap env_cubemap $envmapmask h/mask", light, Rgb(1, 128d / 255, 0));
        probe.Check("$envmap env_cubemap $basealphaenvmapmask 1 $alphatest 1", light,
            SourceRenderTests.Lit(0xffffff, 191d / 255));
    }

    [Fact]
    public void NormalAlphaWinsOverBothOtherMasksAndReflectionFollowsPerturbedNormal()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(0, 0, 0, 0));
        probe.Image("mask", Vtf.Solid(0, 0, 0));
        probe.Image("tilt", Vtf.Solid(218, 128, 218, 64));
        // 45 degrees from +X towards +Y reflects the view onto +Y.
        var faces = Cube(255, 0, 0).Environment!.ToArray();
        faces[2] = new(1, 1, new byte[] { 0, 255, 0, 255 }, true);
        probe.Check("""
            $bumpmap h/tilt $envmap env_cubemap $normalmapalphaenvmapmask 1
            $basealphaenvmapmask 1 $envmapmask h/mask
            """, Dark with { Environment = faces }, Rgb(0, 64d / 255, 0));
    }

    [Theory]
    [InlineData("$basealphaenvmapmask 1")]
    [InlineData("$envmapmask h/mask")]
    public void OrdinaryBumpWithIncompatibleMaskSuppressesTheReflection(string mask)
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(0, 0, 0, 0));
        probe.Image("mask", Vtf.Solid(255, 255, 255));
        probe.Image("flat", Vtf.Solid(128, 128, 255));
        const string options = "$bumpmap h/flat $envmap env_cubemap";
        var light = Cube(255, 0, 0);
        probe.Draw(probe.Resolve(options + " " + mask), light).Expect(Centre, Centre, 0);
        probe.Check(options, light, 0xff0000);
    }

    [Fact]
    public void PreviewEnvironmentIsStableAcrossExplicitOverridesAndHasNoMissingPath()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(0, 0, 0));
        var material = probe.Resolve("$envmap env_cubemap");
        var first = probe.Draw(material, Dark);
        probe.Draw(material, Cube(255, 0, 0)).Expect(Centre, Centre, 0xff0000);
        Assert.True(first.Rgba.Span.SequenceEqual(probe.Draw(material, Dark).Rgba.Span));
        Assert.NotEqual(0u, first.Rgb(Centre, Centre));
        Assert.Empty(material.Missing);
        Assert.Empty(material.Warnings);
    }

    [Fact]
    public void NamedMultiFrameCubeOverridesSceneEnvironment()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(0, 0, 0));
        // Each frame has six faces plus the legacy sphere. Only frame 1 +X is green.
        byte[] faces = Enumerable.Range(0, 14).SelectMany(i => i == 7
            ? new byte[] { 0, 128, 0, 255 } : new byte[] { 255, 0, 0, 255 }).ToArray();
        probe.Image("studio", Vtf.Image(faces, minor: 1, frames: 2, flags: Vtf.EnvMap));
        probe.Check("$envmap h/studio $envmapframe 1", Cube(0, 0, 255), 0x008000);
    }

    [Fact]
    public void DrumStyleDetailModulatesLinearAlbedoBeforeBumpLighting()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(128, 128, 128));
        probe.Image("flat", Vtf.Solid(128, 128, 255));
        probe.Image("grain", Vtf.Solid(0, 128, 255));
        // Mode zero has a neutral midpoint in *linear texture data*. At .8
        // strength the three multipliers are .2, ~1 and 1.8 respectively.
        const string detail = "$detail h/grain $detailscale 5.48 $detailblendfactor .8 $detailblendmode 0";
        double gray = Math.Pow((128d / 255 + .055) / 1.055, 2.4);
        probe.Check("$bumpmap h/flat " + detail, FrontLight, Rgb(gray * .2, gray, gray * 1.8));
    }

    [Theory]
    [InlineData("sdk2013mp", true)]
    [InlineData("sdk2013sp", false)]
    public void StaticTreeWindMovesOnlyTheUpperEdgeOnMp(string baseline, bool moves)
    {
        using var probe = new SurfaceProbe(baseline);
        probe.Image("base", Vtf.Solid(160, 80, 32));
        var tree = probe.Resolve("""
            $treesway 1 $treeswaystatic 1 $treeswayheight 2 $treeswaystartheight .25
            $treeswaystartradius 0 $treeswayradius 300 $treeswaystrength 10 $treeswayscrumblestrength 0
            """);
        // At time zero the static wind displaces the top by about (.5,.5,0).
        // The right edge moves from x=96.75 to ~111 at the top and stays
        // at x=96.75 at the foot of the card. SP has no tree parameters.
        var image = probe.Draw(tree, White);
        image.Expect(102, 40, moves ? 0xa05020u : Background);
        image.Expect(102, 92, Background);
        image.Expect(93, 92, 0xa05020);
        Assert.True(image.Rgba.Span.SequenceEqual(probe.Draw(tree, White).Rgba.Span));
        if (moves) Assert.Empty(tree.Warnings);
    }

    [Fact]
    public void PostLightDetailAddsSrgbColorEvenInDarkness()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(150, 100, 50));
        probe.Image("grain", Vtf.Solid(128, 32, 64));
        probe.Check("$detail h/grain $detailblendfactor 1 $detailblendmode 5", Dark, 0x802040);
    }
}

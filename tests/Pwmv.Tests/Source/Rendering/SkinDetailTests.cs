using System.Numerics;
using Pwmv.Tests.Source.Materials;
using Pwmv.Core.Contracts;
using static Pwmv.Tests.Rendering.RenderFixture;
using static Pwmv.Tests.Source.Rendering.SurfaceProbe;

namespace Pwmv.Tests.Source.Rendering;

[Trait("Category", "PwmvWarp")]
public sealed class SkinDetailTests
{
    private const string Glow = "$selfillum 1 $selfillumfresnelminmaxexp \"[0 1 2]\"";
    private const string Bump = "$bumpmap h/flat";
    // At the centre, N.V = .5. With no lights, only emission remains and
    // enabling Fresnel multiplies the coverage of the glow by .5 squared.
    private static readonly Vector3 Tilt = new(.5f, 0, MathF.Sqrt(.75f));

    [Theory]
    [InlineData("sdk2013mp", true)]
    [InlineData("sdk2013sp", true)]
    [InlineData("sdk2013mp", false)]
    [InlineData("sdk2013sp", false)]
    public void ZeroStrengthDetailBlocksFresnelOnlyOnTheOrdinaryBumpPath(string baseline, bool phong)
    {
        using var probe = new SurfaceProbe(baseline);
        probe.Image("base", Vtf.Solid(255, 0, 0, 204));
        probe.Image("flat", Vtf.Solid(128, 128, 255));
        probe.Image("grain", Vtf.Solid(0, 255, 0));
        var options = $"{Glow} {Bump}" + (phong ? " $phong 1" : "");
        const string layer = " $detail h/grain $detailblendmode 0 $detailblendfactor 0";
        const string fresnel = " $selfillumfresnel 1";
        Pixels Draw(string extra)
        {
            var material = probe.Resolve(options + extra);
            Assert.Empty(material.Warnings);
            return probe.Draw(material, Dark, Tilt);
        }
        var plain = Draw("");
        var angular = Draw(fresnel);
        plain.Expect(Centre, Centre, Rgb(.8, 0, 0));
        angular.Expect(Centre, Centre, Rgb(.2, 0, 0));
        Assert.Equal(plain.Rgba.Span, Draw(layer).Rgba.Span);
        var combined = Draw(layer + fresnel);
        combined.Expect(Centre, Centre, Rgb(phong ? .2 : .8, 0, 0));
        Assert.Equal((phong ? angular : plain).Rgba.Span, combined.Rgba.Span);
    }

    // Red base A=.8, green detail A=.4, strength=.25. Modes 0–4 operate
    // before glow. Fade interpolates A to .7 and base-over takes detail A.
    // Modes 5 and 6 add green after lighting, outside the Fresnel mask.
    [Theory]
    [InlineData(0, .75 * .8 / 4, 0)]
    [InlineData(1, .8 / 4, .25 * .8 / 4)]
    [InlineData(2, .90 * .8 / 4, .10 * .8 / 4)]
    [InlineData(3, .75 * .7 / 4, .25 * .7 / 4)]
    [InlineData(4, .95 * .4 / 4, .05 * .4 / 4)]
    [InlineData(5, .8 / 4, .25)]
    [InlineData(6, .8 / 4, .50)]
    public void SkinCombinesSupportedDetailModesWithAngularGlow(int mode, double red, double green)
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(255, 0, 0, 204));
        probe.Image("flat", Vtf.Solid(128, 128, 255));
        probe.Image("grain", Vtf.Solid(0, 255, 0, 102));
        var material = probe.Resolve($"{Glow} {Bump} $phong 1 $selfillumfresnel 1 " +
            $"$detail h/grain $detailblendmode {mode} $detailblendfactor .25");
        probe.Draw(material, Dark, Tilt).Expect(Centre, Centre, Rgb(red, green, 0));
        Assert.Empty(material.Warnings);
        Assert.Empty(material.Unsupported);
    }

    [Theory]
    [InlineData("sdk2013mp", Bump, -1)]
    [InlineData("sdk2013mp", Bump, 7)]
    [InlineData("sdk2013sp", Bump, 8)]
    [InlineData("sdk2013mp", Bump, 9)]
    [InlineData("sdk2013sp", "$basemapalphaphongmask 1", 7)]
    [InlineData("sdk2013mp", "$basemapalphaphongmask 1", 10)]
    public void OutOfRangeSkinModeReportsTheParameterAndPreservesGlow(string baseline, string path, int mode)
    {
        using var probe = new SurfaceProbe(baseline);
        probe.Image("base", Vtf.Solid(255, 0, 0, 204));
        probe.Image("flat", Vtf.Solid(128, 128, 255));
        probe.Image("grain", Vtf.Solid(0, 255, 0, 102));
        var material = probe.Resolve($"{Glow} {path} $phong 1 $selfillumfresnel 1 $detail h/grain $detailblendmode {mode}");
        var image = probe.Draw(material, Dark, Tilt);
        Assert.Contains("$detailblendmode", material.Unsupported);
        Assert.Equal("material_incomplete", Assert.Single(material.Warnings).Code);
        Assert.Empty(material.Missing);
        image.Expect(Centre, Centre, Rgb(.2, 0, 0));
    }
}

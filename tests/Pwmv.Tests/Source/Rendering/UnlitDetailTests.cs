using Pwmv.Tests.Source.Materials;
using static Pwmv.Tests.Rendering.RenderFixture;
using static Pwmv.Tests.Source.Rendering.SurfaceProbe;

namespace Pwmv.Tests.Source.Rendering;

[Trait("Category", "PwmvWarp")]
public sealed class UnlitDetailTests
{
    // In each HLMV (MP 27428190, SP 397216) toggling $model alone did
    // not change the result of either of these two detail combinations.
    [Theory]
    [InlineData("sdk2013mp", 0)]
    [InlineData("sdk2013mp", 1)]
    [InlineData("sdk2013sp", 0)]
    [InlineData("sdk2013sp", 1)]
    public void ModelFlagDoesNotSwitchOnUnlitDetail(string baseline, int mode)
    {
        using var probe = new SurfaceProbe(baseline);
        probe.Image("base", Vtf.Solid(120, 80, 48));
        probe.Image("grain", Vtf.Image([48, 96, 224, 255, 208, 192, 16, 255], width: 2, flags: Vtf.Point));
        string detail = $"$detail h/grain $detailblendmode {mode} $detailscale 2 $detailblendfactor .63";
        var plain = probe.Resolve("$model 0", "UnlitGeneric");
        var off = probe.Resolve("$model 0 " + detail, "UnlitGeneric");
        var on = probe.Resolve("$model 1 " + detail, "UnlitGeneric");
        var reference = probe.Draw(plain, Dark);
        var disabledFlag = probe.Draw(off, Dark);
        var enabledFlag = probe.Draw(on, Dark);
        reference.Expect(Centre, Centre, 0x785030);
        Assert.All(new[] { plain, off, on }, m => Assert.Empty(m.Warnings));
        Assert.Equal(reference.Rgba.Span, enabledFlag.Rgba.Span);
        Assert.Equal(reference.Rgba.Span, disabledFlag.Rgba.Span);
    }

    // Keep an independent positive control for both blend formulas and
    // the SDK default strength. Suppressing all detail would fail here.
    [Theory]
    [InlineData("sdk2013mp", 0)]
    [InlineData("sdk2013mp", 1)]
    [InlineData("sdk2013sp", 0)]
    [InlineData("sdk2013sp", 1)]
    public void VertexLitDetailDefaultsToFullStrengthAndHonorsFractionalStrength(string baseline, int mode)
    {
        using var probe = new SurfaceProbe(baseline);
        probe.Image("base", Vtf.Solid(255, 0, 0));
        probe.Image("grain", Vtf.Solid(0, 255, 0));
        string options = $"$model 1 $detail h/grain $detailblendmode {mode}";
        // Black detail R removes red in mod2x. Additive contributes only green.
        uint full = mode == 0 ? 0u : 0xffff00u;
        probe.Check(options, White, full);
        probe.Check(options + " $detailblendfactor 1", White, full);
        probe.Check(options + " $detailblendfactor .37", White, mode == 0 ? Rgb(.63, 0, 0) : Rgb(1, .37, 0));
    }
}

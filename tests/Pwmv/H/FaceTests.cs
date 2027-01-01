using System.Numerics;
using System.Text;
using Pipewrench.Assets.Studio;
using Pipewrench.Tests.Pwmv.D;
using Pipewrench.Tests.Pwmv.F;
using Pipewrench.Tests.Pwmv.FM;
using Pwmv.Core.Contracts;
using Pwmv.Core.Models;
using Pwmv.Core.Rendering;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;
using static Pipewrench.Tests.Pwmv.H.SurfaceProbe;

namespace Pipewrench.Tests.Pwmv.H;

[Trait("Category", "PwmvWarp")]
public sealed class FaceTests
{
    // Give the first two panels the same skin slot and separate 172-byte
    // mstudioeyeball_t records. Both panels have identical UVs. Moving just
    // the eye origins in opposite directions should reverse iris coverage.
    private static ModelSet Eyes(float offset)
    {
        using var panels = Panels.Create();
        using var source = panels.Root.Open(default);
        int start = (int)source.Length;
        var mdl = new byte[start + 2 * 172];
        source.ReadExactly(mdl.AsSpan(0, start));
        const int model = 1800, meshes = model + 2 * 148;
        D.Models.Ints(mdl, 76, mdl.Length);
        D.Models.Ints(mdl, model + 100, 2, start - model);
        for (int i = 0; i < 2; i++)
        {
            int mesh = meshes + i * 116, eye = start + i * 172;
            D.Models.Ints(mdl, mesh, 0);
            D.Models.Ints(mdl, mesh + 24, 1, i);
            // Bone 0 starts at X=1.5. Eye centres are .5 behind the planes.
            float y = i == 0 ? -4 + offset : -2 - offset;
            Panels.Float(mdl, eye + 8, -2, y, 0, 0, .5f, 0, 0, 1, 1, 0, 0);
            Panels.Float(mdl, eye + 60, 1);
            mdl[eye + 140] = 1; // non-FACS
        }
        var files = new ModelSet(ModelSet.Mug, mdl, panels.Context);
        foreach (var (path, file) in panels.Files.Where(p => p.Key != ModelSet.Mug))
        {
            using var input = file.Open(default);
            byte[] data = new byte[input.Length];
            input.ReadExactly(data);
            files.Add(path, data);
        }
        return files;
    }

    [Fact]
    public void EyeFixtureCarriesDistinctBoneLocalCentresAndOneMaterialIndex()
    {
        using var files = Eyes(.35f);
        var doc = new ModelReader().Read(files.Root, files, default);
        var model = Assert.IsType<SourceMdlFileData49>(doc.Mdl).theBodyParts[0].theModels[0];
        Assert.Equal(2, model.theEyeballs.Count);
        Assert.Equal(-3.65, model.theEyeballs[0].org.y, 4);
        Assert.Equal(-2.35, model.theEyeballs[1].org.y, 4);
        Assert.All(model.theEyeballs, eye => Assert.Equal(0, eye.theTextureIndex));
        Assert.Equal(new[] { 0, 1 }, model.theMeshes.Take(2).Select(m => m.materialParam));
    }

    [Fact]
    public void SharedEyesMaterialProjectsEachIrisFromItsOwnMdlOrigin()
    {
        using var renderer = new SceneRenderer(useWarp: true);
        uint[] Sample(float offset)
        {
            var files = Eyes(offset);
            files.Add("materials/lab/iris.vtf", Vtf.Image([0, 255, 0, 0, 0, 255, 0, 255], width: 2,
                flags: Vtf.Point | Vtf.ClampS | Vtf.EightBitAlpha));
            files.Add("materials/lab/sclera.vtf", Vtf.Solid(255, 0, 0));
            files.Add("materials/lab/black.vtf", Vtf.Solid(0, 0, 0));
            Panels.Material(files, "signal", "Eyes", "sclera", "$iris lab/iris $glint lab/black");
            using var scene = SourceEntry.Load(files);
            var frame = scene.Evaluate(scene.Initial, default);
            var image = RenderEyes(renderer, frame, White);
            return [image.Rgb(40, 60), image.Rgb(80, 60)];
        }
        var original = Sample(.35f);
        var flipped = Sample(-.35f);
        // Only ask which side is green. The U sign is a separate convention.
        Assert.Contains(original, c => (c & 0x00ff00) >= 0xfc00 && (c & 0xff00ff) == 0);
        Assert.Contains(original, c => (c & 0xff0000) >= 0xfc0000 && (c & 0x00ffff) == 0);
        Assert.Equal(original.Reverse(), flipped);
    }

    [Theory]
    [InlineData(0, 0x800000)]
    [InlineData(1, 0x8000ff)]
    public void EyeRefractUsesIrisWithoutBaseTextureAndAddsCornealReflection(int gloss, int expected)
    {
        var files = Eyes(0);
        files.Add("materials/lab/signal.vmt", Encoding.ASCII.GetBytes($$"""
            EyeRefract {
                $iris lab/iris $corneatexture lab/cornea $ambientoccltexture lab/ao
                $envmap env_cubemap $glossiness {{gloss}} $parallaxstrength 0
            }
            """));
        // A=0 disables iris noise and extra corneal lighting. It must not
        // hide the iris as it would in the older Eyes program.
        files.Add("materials/lab/iris.vtf", Vtf.Solid(128, 0, 0, 0));
        files.Add("materials/lab/cornea.vtf", Vtf.Solid(128, 128, 128, 0));
        files.Add("materials/lab/ao.vtf", Vtf.Solid(255, 255, 255));
        using var scene = SourceEntry.Load(files);
        using var renderer = new SceneRenderer(useWarp: true);
        var frame = scene.Evaluate(scene.Initial, default);
        var image = RenderEyes(renderer, frame, White with { Environment = Cube(0, 0, 255).Environment });
        image.Expect(40, 60, (uint)expected);
        Assert.Empty(frame.Meshes[0].Material.Warnings);
        var rows = scene.Inspect("textures", frame, default).Rows.Where(r => r.Index == 0);
        var textures = rows.ToDictionary(r => r.Name!, r => r.Fields.GetProperty("srgb").GetBoolean());
        Assert.True(textures["materials/lab/iris.vtf"]);
        Assert.False(textures["materials/lab/cornea.vtf"]);
        Assert.True(textures["materials/lab/ao.vtf"]);
    }

    private static Pixels RenderEyes(IRenderer renderer, SceneFrame frame, Lighting light) =>
        renderer.Draw(new(frame, new(Vector3.Zero, 6, 0, 0, 0, 90), Background, new(240, 120), light));

    [Theory]
    [InlineData("[1 0 0]", 0.25)]
    [InlineData("[-1 0 0]", 0)]
    public void TeethDarkenWithMouthDirectionAndIllumination(string forward, double gain)
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(128, 96, 48));
        probe.Check($"$forward \"{forward}\" $illumfactor .25", White, SourceRenderTests.Lit(0x806030, gain), "Teeth");
    }

    [Fact]
    public void TeethHighlightUsesBaseAlphaEvenWhenTheNormalHasZeroAlpha()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(0, 0, 0, 128));
        probe.Image("normal", Vtf.Solid(128, 128, 255, 0));
        probe.Check("$bumpmap h/normal $phongexponent 4 $forward \"[1 0 0]\" $illumfactor .5",
            FrontLight, SourceRenderTests.Lit(0xffffff, .5 * 128 / 255), "Teeth");
    }
}

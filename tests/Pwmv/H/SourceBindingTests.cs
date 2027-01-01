using System.Numerics;
using System.Text;
using Pipewrench.Tests.Pwmv.F;
using Pipewrench.Tests.Pwmv.FM;
using Pwmv.Core.Contracts;
using Pwmv.Core.Rendering;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.H;

[Trait("Category", "PwmvWarp")]
public sealed class SourceBindingTests
{
    [Theory]
    [InlineData("sdk2013sp", 44)]
    [InlineData("sdk2013mp", 49)]
    public void NormalFrameSelectedByProxyUsesSkinnedTangentAndSurvivesLodChanges(string baseline, int version)
    {
        var files = Panels.Create(version, baseline);
        // In the first panel N=+X, T=+Y and W=-1, so a green normal points along -Z.
        files.Add("materials/lab/bump.vtf", Vtf.Image([128, 128, 255, 255, 128, 255, 128, 255], frames: 2));
        Panels.Material(files, "signal", "VertexLitGeneric", "green", """
            ">=DX90" { "$bumpmap" "lab/bump" }
            "<DX90" { "$bumpmap" "lab/absent_dx8" }
            "$bumpframe" "0"
            Proxies { LinearRamp { initialValue 1 rate 8 resultVar "$bumpframe" } }
            """);
        using var scene = SourceEntry.Load(files);
        using var renderer = new SceneRenderer(useWarp: true);
        int opened = files.Streams.Count;
        Pixels Draw(ModelState state)
        {
            var frame = scene.Evaluate(state, default);
            return renderer.Draw(new(frame, new(Vector3.Zero, 6, 0, 0, 0, 90), Background, new(240, 120),
                new(new Vector3[6], -Vector3.UnitZ, Vector3.One)));
        }
        var first = Draw(scene.Initial);
        Draw(scene.Initial with { Lod = 1, Skin = 1 }).Expect(32, 45, 0xc8bc28);
        var again = Draw(scene.Initial);
        Assert.True(first.Rgba.Span.SequenceEqual(again.Rgba.Span));
        Assert.Equal(opened, files.Streams.Count);
        first.Expect(40, 60, 0x24a848);
        var material = scene.Evaluate(scene.Initial, default).Meshes[0].Material;
        Assert.Empty(material.Warnings);
        Assert.DoesNotContain(scene.Info.Dependencies, d => d.Path.Contains("absent_dx8"));
        Assert.Equal(version == 49, scene.Info.Warnings.Any(w => w.Code == "unverified_format"));
    }

    [Theory]
    [InlineData(0, "Trilinear")]
    [InlineData(2, "Trilinear")]
    [InlineData(0x10, "Anisotropic")]
    [InlineData(0x13, "Point")]
    public void PatchedLodBindsAuthoredMipsInBothColorSpaces(int flags, string filter)
    {
        var files = Panels.Create();
        byte[] low = [255, 128, 128, 64], high = [128, 128, 255, 192, 128, 255, 128, 128];
        files.Add("materials/lab/dual.vtf", Vtf.Image([.. low, .. high], width: 2, mips: 2,
            flags: flags | Vtf.ClampS | Vtf.EightBitAlpha));
        Panels.Material(files, "parent", "VertexLitGeneric", "green", "$bumpmap lab/stale");
        files.Add("materials/lab/cheap_swap.vmt", Encoding.ASCII.GetBytes("""
            Patch {
                include "materials/lab/parent.vmt"
                replace { $basetexture lab/dual $bumpmap lab/dual }
            }
            """));
        using var scene = SourceEntry.Load(files);
        int opened = files.Streams.Count;
        var frame = scene.Evaluate(scene.Initial with { Skin = 1, Lod = 1 }, default);
        var material = frame.Meshes[0].Material;
        Assert.Equal(3, material.Index);
        Assert.Equal("cheap_swap", material.Name);
        Assert.DoesNotContain(scene.Info.Dependencies, d => d.Path.Contains("stale"));
        var maps = material.Textures.Where(t => t.Width == 2 && t.Height == 1 && t.Rgba.Span.SequenceEqual(high)).ToArray();
        Assert.Equal(new[] { false, true }, maps.Select(t => t.Srgb).Order());
        foreach (var map in maps)
        {
            Assert.False(map.GenerateMips);
            Assert.Equal(low, Assert.Single(map.Mips).ToArray());
            Assert.Equal(filter, map.Filter.ToString());
            Assert.True(map.ClampU);
            Assert.False(map.ClampV);
        }
        var rows = scene.Inspect("textures", frame, default).Rows.Where(r => r.Index == 3).ToArray();
        Assert.Equal(new[] { false, true }, rows.Select(r => r.Fields.GetProperty("srgb").GetBoolean()).Order());
        Assert.All(rows, r =>
        {
            Assert.Equal("materials/lab/dual.vtf", r.Name);
            Assert.Equal(2, r.Fields.GetProperty("levels").GetInt32());
        });
        Assert.Equal(opened, files.Streams.Count);
        Assert.Empty(material.Warnings);
    }

    [Fact]
    public void MinificationUsesTheAuthoredNormalMipInThePixelShader()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(160, 80, 32));
        // One UV span is ~64.5 pixels. A 128x transform on a 2-wide map
        // forces the authored +Y level instead of the flat top or its average.
        probe.Image("normal", Vtf.Image([255, 128, 128, 255, 128, 128, 255, 255, 128, 128, 255, 255],
            width: 2, mips: 2, flags: Vtf.Point));
        probe.Check("$bumpmap h/normal $basetexturetransform \"center 0 0 scale 128 1 rotate 0 translate 0 0\"",
            SurfaceProbe.FrontLight with { Direction = Vector3.UnitY }, 0xa05020);
    }

    [Fact]
    public void EntityProxyAndBrokenExtraMapsDoNotDisableWorkingSelfIllumOrOtherMeshes()
    {
        var files = Panels.Create();
        files.Add("materials/lab/glow.vtf", Vtf.Solid(255, 0, 0, 128));
        files.Add("materials/lab/bad.vtf", Vtf.Solid(10, 20, 30)[..^1]);
        Panels.Material(files, "signal", "VertexLitGeneric", "glow", """
            $selfillum 1 $detail lab/bad $envmap lab/lost_cube $unknown 9
            Proxies { PlayerSpeed { resultVar "$selfillum" } }
            """);
        Panels.Material(files, "custom", "UnlitGeneric", "blue");
        using var scene = SourceEntry.Load(files);
        using var renderer = new SceneRenderer(useWarp: true);
        var frame = scene.Evaluate(scene.Initial, default);
        var image = renderer.Draw(new(frame, new(Vector3.Zero, 6, 0, 0, 0, 90), Background, new(240, 120), SurfaceProbe.Dark));
        image.Expect(80, 60, 0x2448b4);
        Assert.Empty(frame.Meshes[1].Material.Warnings);
        var warning = Assert.Single(frame.Warnings, w => w.Code == "material_incomplete");
        Assert.Equal(1, warning.Count);
        var row = Assert.Single(scene.Inspect("materials", frame, default).Rows, r => r.Index == 0).Fields;
        var unsupported = row.GetProperty("unsupported").EnumerateArray().Select(e => e.GetString()).ToArray();
        Assert.Contains("Proxies/PlayerSpeed", unsupported);
        Assert.Contains("$unknown", unsupported);
        Assert.Contains(row.GetProperty("missing").EnumerateArray(), e => e.GetString() == "materials/lab/lost_cube.vtf");
        Assert.Contains("materials/lab/bad.vtf", warning.Message);
        image.Expect(40, 60, SurfaceProbe.Rgb(128d / 255, 0, 0));
        Assert.DoesNotContain("$selfillum", unsupported);
    }
}

using System.Numerics;
using Pipewrench.Assets.Studio;
using Pipewrench.Tests.Pwmv.D;
using Pipewrench.Tests.Pwmv.F;
using Pipewrench.Tests.Pwmv.FM;
using Pwmv.Core.Contracts;
using Pwmv.Core.Models;
using Pwmv.Core.Source;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;
using static Pipewrench.Tests.Pwmv.H.SurfaceProbe;

namespace Pipewrench.Tests.Pwmv.H;

[Trait("Category", "PwmvWarp")]
public sealed class MaterialRegressionTests
{
    [Theory]
    [InlineData("sdk2013sp")]
    [InlineData("sdk2013mp")]
    public void SoldierDx90ModelUsesTheIndependentSelfIllumMask(string template)
    {
        using var probe = new SurfaceProbe(template);
        probe.Image("body", Vtf.Solid(220, 100, 50));
        probe.Image("mask", Vtf.Solid(0, 255, 0));
        probe.Image("normal", Vtf.Solid(128, 128, 255));
        probe.Check("""
            $phong 1 $bumpmap h/normal $selfillum 1
            ">=dx90_20b" { $basetexture h/body $selfillummask h/mask }
            "<DX90_20b" { $basetexture h/obsolete }
            """, Dark, 0x006400);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, .4)]
    public void MpUnlitModelPassLeavesDetailInactive(int mode, double amount)
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(128, 64, 32));
        probe.Image("checks", Vtf.Solid(255, 0, 0));
        string options = FormattableString.Invariant($"$model 1 $detail h/checks $detailblendmode {mode} $detailblendfactor {amount}");
        probe.Check(options, Dark, 0x804020, "UnlitGeneric");
    }

    [Fact]
    public void MountedStudioCubeAcceptsUnquotedTintAndSceneOverride()
    {
        using var scene = new MaterialFixture();
        scene.Card("surface", Vtf.Solid(0, 0, 0),
            "$envmap env_cubemap $envmaptint .5 .25 .75 $multipass 1", "VertexLitGeneric");
        byte[] faces = Enumerable.Repeat(new byte[] { 255, 0, 0, 255 }, 7).SelectMany(a => a).ToArray();
        scene.Files.Add("materials/hlmv/cubemap.vtf", Vtf.Image(faces, flags: Vtf.EnvMap));
        var m = scene.Resolve("surface");
        Assert.Empty(m.Warnings);
        using var renderer = Warp();
        var shot = Shot(Quad(m));
        renderer.Draw(shot with { Light = Dark }).Expect(64, 48, Rgb(Math.Pow(.5, 2.2), 0, 0));
        renderer.Draw(shot with { Light = Cube(0, 255, 0) }).Expect(64, 48, Rgb(0, Math.Pow(.25, 2.2), 0));
    }

    [Fact]
    public void NamedCubeUsesTheSelectedFrameAndEachFacesOriginalMipChain()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(0, 0, 0));
        var payload = new List<byte>();
        foreach (int area in new[] { 1, 4 })
        for (byte face = 0; face < 14; face++)
        for (int i = 0; i < area; i++)
            payload.AddRange(new byte[] { face, (byte)area, 0, 255 });
        probe.Image("cube", Vtf.Image(payload.ToArray(), width: 2, height: 2, frames: 2, mips: 2, flags: Vtf.EnvMap));
        var m = probe.Resolve("$envmap h/cube $envmapframe 1");
        Assert.Empty(m.Warnings);
        var faces = m.Textures.Where(t => t.Width == 2).ToArray();
        Assert.Equal(6, faces.Length);
        for (int i = 0; i < 6; i++)
        {
            Assert.True(faces[i].ClampU && faces[i].ClampV);
            Assert.Equal(new byte[] { (byte)(7 + i), 4, 0, 255 }, faces[i].Rgba[..4].ToArray());
            Assert.Equal(new byte[] { (byte)(7 + i), 1, 0, 255 }, Assert.Single(faces[i].Mips).ToArray());
        }
    }

    [Fact]
    public void FixedTimeMathProxiesRespectComponentsAndOrdering()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(255, 255, 255));
        var m = probe.Resolve("""
            $param "[.2 .75 .5]"
            Proxies {
                WrapMinMax { srcVar1 1.25 resultVar $n }
                LessOrEqual { srcVar1 $n srcVar2 .4 lessEqualVar "$param[1]" greaterVar "$param[2]" resultVar $a }
                Exponential { srcVar1 0 scale $a maxVal .8 resultVar $alpha }
            }
            """);
        Assert.Empty(m.Warnings);
        Assert.Equal(.75f, m.Tint.W);
    }

    [Fact]
    public void CornealRayMissIsClippedOnlyWhenBothOptionsAreSet()
    {
        using var probe = new SurfaceProbe();
        probe.Image("iris", Vtf.Solid(120, 25, 25, 0));
        probe.Image("base", Vtf.Solid(0, 0, 0));
        const string options = "$iris h/iris $eyeorigin \"[-1 2 0]\" $eyeballradius .5 $raytracesphere 1";
        var keep = probe.Resolve(options, "EyeRefract");
        var clip = probe.Resolve(options + " $spheretexkillcombo 1", "EyeRefract");
        probe.Draw(keep, White).Expect(Centre, Centre, 0x781919);
        probe.Draw(clip, White).Expect(Centre, Centre, Background);
    }

    [Fact]
    public void MathProxiesCanComposeTextureColorsWithoutScalarConversion()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(255, 255, 255));
        var m = probe.Resolve("""
            $a "[.5 .25 1]" $b "[2 0 1]"
            Proxies {
                Multiply { srcVar1 $a srcVar2 $b resultVar $tmp }
                Equals { srcVar1 $tmp resultVar $color }
            }
            """);
        Assert.Empty(m.Warnings);
        Assert.Equal(new Vector4(1, 0, 1, 1), m.Tint);
    }

    [Fact]
    public void FresnelCanIlluminateAnOpaqueBaseWithoutAlphaFlags()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(128, 128, 128));
        probe.Image("normal", Vtf.Solid(128, 128, 255));
        probe.Check("$selfillum 1 $selfillumfresnel 1 $bumpmap h/normal", Dark, 0x808080);
    }

    [Fact]
    public void NoBumpPhongFastPathUsesTheBaseMaskAndConstantPower()
    {
        using var probe = new SurfaceProbe();
        probe.Image("base", Vtf.Solid(0, 0, 0, 128));
        var light = FrontLight with { Direction = new(.8f, .6f, 0) };
        double term = 128d / 255 * Math.Pow(.8, 5);
        probe.Check("$phong 1 $phongexponent 4 $basemapalphaphongmask 1 $phongfresnelranges \"[1 1 1]\"",
            light, Rgb(term, term, term));
    }

    [Fact]
    public void CompressedDirectionsPrecedeBoneRotationAndLeaveWireframeUnchanged()
    {
        using var files = Panels.Create();
        Panels.Material(files, "signal", "VertexLitGeneric", "white");
        files.Add("materials/lab/white.vtf", Vtf.Solid(255, 255, 255));
        var doc = new ModelReader().Read(files.Root, files, default);
        var mdl = Assert.IsType<SourceMdlFileData49>(doc.Mdl);
        var vtx = Assert.IsType<SourceVtxFileData07>(doc.Vtx);
        var vvd = Assert.IsType<SourceVvdFileData04>(doc.Vvd);
        var raw = Vector3.Normalize(new Vector3(2, 3, 5));
        for (int i = 0; i < 4; i++)
        {
            var v = vvd.theVertexes[i];
            v.normalX = raw.X;
            v.normalY = raw.Y;
            v.normalZ = raw.Z;
            var t = vvd.theTangents[i];
            t.x = -.8320503f;
            t.y = .5547002f;
            t.z = 0;
            t.w = -1;
            vvd.theTangents[i] = t;
        }
        var geometry = new SourceGeometry(mdl, vtx, vvd, default);
        var materials = new SourceMaterialResolver(files, "sdk2013mp", mdl, vtx, geometry, default);
        var state = new ModelState(0, 0, 0, 0, new Dictionary<int, int> { [0] = 0 }, "textured", []);
        var turn = Matrix4x4.CreateRotationX(.4f);
        var bone = Matrix4x4.CreateTranslation(1.5f, 0, 0) * turn;
        var pose = new Pose([new(0, "root", null, bone)], [], [], []);
        var packed = geometry.Draw(state, pose, materials, default)[0];
        var debug = geometry.Draw(state with { Mode = "wireframe" }, pose, materials, default)[0];
        // Six-bit triangle coordinates are (12.6,18.9) -> (12,18,33).
        Vector3 expected = Vector3.TransformNormal(Vector3.Normalize(new Vector3(12, 18, 33)), turn);
        for (int i = 0; i < packed.Vertices.Length; i++)
        {
            var v = packed.Vertices.Span[i];
            var d = debug.Vertices.Span[i];
            Assert.Equal(d.Position, v.Position);
            Assert.Equal(-1, v.Tangent.W);
            var expectedTangent = Vector3.TransformNormal(Vector3.Normalize(new Vector3(-38, 26, -1)), turn);
            Assert.True(Vector4.Distance(new Vector4(expectedTangent, -1), v.Tangent) < .00001f);
            Assert.True(Vector3.Distance(expected, v.Normal) < .00001f);
            Assert.True(Vector3.Distance(Vector3.TransformNormal(raw, turn), d.Normal) < .00001f);
        }

        // Raw N is perpendicular to L. The packed normal yields visible light.
        var light = Vector3.TransformNormal(Vector3.Normalize(new Vector3(-5, 0, 2)), turn);
        using var renderer = Warp();
        var camera = new Camera(Vector3.Transform(new Vector3(0, -4, 0), turn), 6, 0, 0, 0, 90);
        var image = renderer.Draw(Shot(packed) with { Camera = camera, Light = FrontLight with { Direction = light } });
        double gain = Vector3.Dot(expected, light);
        image.Expect(64, 48, Rgb(gain, gain, gain));
    }
}

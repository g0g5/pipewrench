using System.Numerics;
using Pwmv.Core.Contracts;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.FM;

public sealed class MaterialWarpTests
{
    // Effective irradiance from the SP and MP crate captures. Supply it explicitly
    // because the renderer's generic default is shared with other model families.
    private static readonly Lighting Crate = new(Enumerable.Repeat(new Vector3(.3f), 6).ToArray(),
        Vector3.UnitX, Vector3.One);

    private static Pixels Render(IRenderer warp, Lighting light, params DrawMesh[] meshes)
    {
        ModelState state = new(null, null, null, null, new Dictionary<int, int>(), "textured", []);
        return warp.Draw(new(new(state, new([], [], [], []), meshes, []), Front, Background, new(128, 96), light));
    }

    private static DrawMesh Card(Material m, int x, Vector3 normal, bool reverse = false)
    {
        // At distance 4 and 90 degrees horizontal FOV, 1 model unit spans 16 pixels.
        var q = Quad(m, new(0, (x - 64) / 16f, 0), .43f);
        return q with
        {
            Vertices = q.Vertices.ToArray().Select(v => v with { Normal = normal }).ToArray(),
            Indices = reverse ? new[] { 2, 1, 0, 3, 2, 0 } : q.Indices
        };
    }

    // IEC 61966-2-1 transfer, before rounding to the readback's 8 bits per channel.
    private static uint Shaded(double irradiance)
    {
        uint Channel(double value)
        {
            double s = value / 255;
            double linear = irradiance * (s <= .04045 ? s / 12.92 : Math.Pow((s + .055) / 1.055, 2.4));
            return (uint)Math.Round(255 * (linear <= .0031308
                ? 12.92 * linear : 1.055 * Math.Pow(linear, 1 / 2.4) - .055));
        }
        return Channel(160) << 16 | Channel(96) << 8 | Channel(32);
    }

    [Fact]
    public void WarpControlChecksCameraCullingAndTransferWithoutTheSourceLoader()
    {
        using var warp = Warp();
        Texture baseMap = new(1, 1, new byte[] { 160, 96, 32, 255 }, true);
        var lit = Surface(Vector4.One, "lit") with { Textures = [baseMap] };
        var pixels = Render(warp, Crate, Card(lit, 24, Vector3.UnitX), Card(lit, 48, Vector3.UnitZ),
            Card(lit, 80, Vector3.UnitX, reverse: true), Card(lit with { Program = "unlit" }, 104, Vector3.UnitZ));
        pixels.Expect(24, 48, Shaded(1.3));
        pixels.Expect(48, 48, Shaded(.3));
        pixels.Expect(80, 48, Background);
        pixels.Expect(104, 48, 0xa06020);
    }

    [Fact]
    public void WarpControlChecksLinearBlendAndCutoffEqualityWithTheSharedShaders()
    {
        using var warp = Warp();
        Texture alpha = new(1, 1, new byte[] { 255, 0, 0, 128 }, true);
        var glass = Surface(new(1, 1, 1, .5f)) with { Blend = BlendMode.Alpha, Textures = [alpha] };
        var cut = Surface(Vector4.One) with
        {
            Blend = BlendMode.Masked, AlphaCutoff = .6f,
            Textures = [new(1, 1, new byte[] { 255, 0, 0, 153 }, true)]
        };
        var pixels = Render(warp, Crate, Card(glass, 48, Vector3.UnitX), Card(cut, 64, Vector3.UnitX),
            Card(glass with { Blend = BlendMode.Additive }, 80, Vector3.UnitX), Quad(Surface(Blue), -Vector3.UnitX));
        pixels.Expect(48, 48, 0x8900e0);
        pixels.Expect(64, 48, 0xff0000);
        pixels.Expect(80, 48, 0x8900ff);
    }

    [Fact]
    public void HalfLambertRespondsToSceneLightDirectionAndSignedAmbientFaces()
    {
        using var scene = new MaterialFixture();
        scene.Card("half", Vtf.Solid(160, 96, 32), "$halflambert 1", "VertexLitGeneric");
        var material = scene.Resolve("half");
        var faces = new Vector3[6];
        faces[4] = new(.1f);
        faces[5] = new(.4f);
        using var warp = Warp();
        var lighting = new Lighting(faces, -Vector3.UnitZ, new(.5f));
        var pixels = Render(warp, lighting, Card(material, 48, Vector3.UnitZ), Card(material, 80, -Vector3.UnitZ));
        pixels.Expect(48, 48, Shaded(.1));
        pixels.Expect(80, 48, Shaded(.9));
    }

    [Theory]
    [InlineData("sdk2013sp")]
    [InlineData("sdk2013mp")]
    public void OrdinaryHalfAndUnlitHaveDifferentSideLightingAndUseSrgb(string baseline)
    {
        using var scene = new MaterialFixture(baseline);
        var ink = Vtf.Solid(160, 96, 32);
        scene.Card("ordinary", ink, shader: "VertexLitGeneric");
        scene.Card("half", ink, "$halflambert 1", "VertexLitGeneric");
        scene.Card("flat", ink);
        var lit = scene.Resolve("ordinary");
        var half = scene.Resolve("half", 1);
        var flat = scene.Resolve("flat", 2);
        Assert.All(new[] { lit, half, flat }, m => Assert.Empty(m.Warnings));

        using var warp = Warp();
        var pixels = Render(warp, Crate, Card(lit, 24, Vector3.UnitZ), Card(half, 44, Vector3.UnitZ),
            Card(flat, 64, Vector3.UnitZ), Card(lit, 84, Vector3.UnitX), Card(half, 104, new(-.6f, 0, .8f)));
        pixels.Expect(24, 48, Shaded(.3));
        pixels.Expect(44, 48, Shaded(.55)); // .30 + (.5 + .5 * 0)^2
        pixels.Expect(64, 48, 0xa06020);
        pixels.Expect(84, 48, Shaded(1.3));
        pixels.Expect(104, 48, Shaded(.34)); // negative cosine still contributes
    }

    [Fact]
    public void HalfLambertInterpolatesVertexIrradianceAcrossTheTriangle()
    {
        using var scene = new MaterialFixture();
        scene.Card("half", Vtf.Solid(160, 96, 32), "$halflambert 1", "VertexLitGeneric");
        var mesh = Quad(scene.Resolve("half"));
        var vertices = mesh.Vertices.ToArray().Select(v => v with
        {
            Normal = v.Uv.X == 0 ? new(-.8f, 0, .6f) : new(.8f, 0, .6f)
        }).ToArray();
        using var warp = Warp();
        var pixels = Render(warp, Crate, mesh with { Vertices = vertices });
        // The two edges have .31 and 1.11 irradiance. Evaluating a normalized
        // interpolated normal at the midpoint instead would give about .55.
        pixels.Expect(64, 48, Shaded(.71));
    }

    [Fact]
    public void MixedFallbacksRemainLitAndOpaqueWhileTheirNeighborsKeepTheirPrograms()
    {
        using var scene = new MaterialFixture();
        var ink = Vtf.Solid(160, 96, 32, 18);
        scene.Card("good", ink);
        scene.Card("custom", ink, "$translucent 1 $additive 1 $alpha 0.1", "StudioSpecial");
        scene.Card("partial", ink, "$unsupportedFeature 1");
        scene.Card("bad", [0, 1, 2], "$additive 1");
        var good = scene.Resolve("good");
        var custom = scene.Resolve("custom", 1);
        var partial = scene.Resolve("partial", 2);
        var missing = scene.Resolve("missing", 3);
        var broken = scene.Resolve("bad", 4);
        Assert.Empty(good.Warnings);
        Assert.Equal("StudioSpecial", custom.Shader);
        Assert.Contains(partial.Warnings, w => w.Code == "material_incomplete");
        Assert.All(new[] { custom, missing, broken }, m =>
        {
            Assert.Equal(BlendMode.Opaque, m.Blend);
            Assert.Contains(m.Warnings, w => w.Code == "material_fallback");
        });

        using var warp = Warp();
        var pixels = Render(warp, Crate, Card(good, 24, Vector3.UnitZ), Card(custom, 40, Vector3.UnitZ),
            Card(partial, 56, Vector3.UnitZ), Card(missing, 72, Vector3.UnitZ),
            Card(missing, 88, Vector3.UnitX), Card(broken, 104, Vector3.UnitX));
        pixels.Expect(24, 48, 0xa06020);
        pixels.Expect(40, 48, Shaded(.3));
        pixels.Expect(56, 48, 0xa06020);
        uint side = pixels.Rgb(72, 48) & 255;
        uint front = pixels.Rgb(88, 48) & 255;
        Assert.True(side > 0 && front > side + 10);
        pixels.Expect(72, 48, side * 0x010101);
        pixels.Expect(88, 48, front * 0x010101);
        pixels.Expect(104, 48, front * 0x010101);
    }

    [Fact]
    public void ExplicitCutoffAndNoCullControlWhichBackFacesRevealTheOpaqueLayer()
    {
        using var scene = new MaterialFixture();
        const string mask = "$alphatest 1 $alphatestreference 0.6";
        scene.Card("below", Vtf.Solid(255, 0, 0, 152), mask + " $nocull 1");
        scene.Card("equal", Vtf.Solid(255, 0, 0, 153), mask + " $nocull 1");
        scene.Card("single", Vtf.Solid(255, 0, 0), mask);
        scene.Card("behind", Vtf.Solid(0, 0, 255));
        using var warp = Warp();
        var pixels = Render(warp, Crate, Card(scene.Resolve("below"), 48, Vector3.UnitX, true),
            Card(scene.Resolve("equal", 1), 64, Vector3.UnitX, true),
            Card(scene.Resolve("single", 2), 80, Vector3.UnitX, true),
            Quad(scene.Resolve("behind", 3), -Vector3.UnitX));
        pixels.Expect(48, 48, 0x0000ff);
        pixels.Expect(64, 48, 0xff0000); // 153/255 equals 0.6
        pixels.Expect(80, 48, 0x0000ff);
    }

    [Theory]
    [InlineData("UnlitGeneric")]
    [InlineData("VertexLitGeneric")]
    public void TranslucentAndAdditiveUseTextureAlphaAndModulationOverBlue(string shader)
    {
        using var scene = new MaterialFixture();
        var red = Vtf.Solid(255, 0, 0, 128);
        scene.Card("glass", red, "$translucent 1 $alpha 0.5", shader);
        scene.Card("glow", red, "$translucent 1 $additive 1 $alpha 0.5", shader);
        scene.Card("blue", Vtf.Solid(0, 0, 255));
        using var warp = Warp();
        var uniform = new Lighting(Enumerable.Repeat(Vector3.One, 6).ToArray(), Vector3.UnitX, Vector3.Zero);
        var pixels = Render(warp, uniform, Card(scene.Resolve("glass"), 48, Vector3.UnitX),
            Card(scene.Resolve("glow", 1), 80, Vector3.UnitX), Quad(scene.Resolve("blue", 2), -Vector3.UnitX));
        // Current D3D11 sRGB render target blends in linear space. Source alpha
        // is 64/255. The destination contributes 191/255 for Alpha and 1 for Additive.
        pixels.Expect(48, 48, 0x8900e0);
        pixels.Expect(80, 48, 0x8900ff);
    }

    [Theory]
    [InlineData("$vertexcolor", 0x000000)]
    [InlineData("$vertexalpha", (int)Background)]
    public void OnlyUnlitReadsTheRequestedVertexChannel(string flag, int unlitRgb)
    {
        using var scene = new MaterialFixture();
        using var warp = Warp();
        var ink = Vtf.Solid(160, 96, 32);
        scene.Card("flat", ink, flag + " 1");
        scene.Card("lit", ink, flag + " 1", "VertexLitGeneric");
        Vector4 changed = flag == "$vertexcolor" ? new(0, 0, 0, 1) : new(1, 1, 1, 0);
        DrawMesh WithColor(Material material, int x, Vector4 color)
        {
            var mesh = Card(material, x, Vector3.UnitX);
            return mesh with { Vertices = mesh.Vertices.ToArray().Select(v => v with { Color = color }).ToArray() };
        }
        var flat = scene.Resolve("flat");
        var lit = scene.Resolve("lit", 1);
        Assert.Empty(flat.Warnings);
        Assert.Empty(lit.Warnings);
        var pixels = Render(warp, Crate, WithColor(flat, 40, Vector4.One), WithColor(flat, 56, changed),
            WithColor(lit, 72, Vector4.One), WithColor(lit, 88, changed));
        pixels.Expect(40, 48, 0xa06020);
        pixels.Expect(56, 48, (uint)unlitRgb);
        pixels.Expect(72, 48, Shaded(1.3));
        pixels.Expect(88, 48, Shaded(1.3));
    }

    [Fact]
    public void MpUnlitDetailModeZeroWithoutStrengthPreservesTheModelImage()
    {
        // MP HLMV 27428190 produced identical RGB images with these model flags.
        // Use a contrasting pattern so a nonzero amount is observable on the quad.
        using var scene = new MaterialFixture("sdk2013mp");
        var ink = Vtf.Solid(160, 96, 32);
        scene.Texture("grain", Vtf.Image([0, 0, 0, 255, 255, 255, 255, 255], width: 2));
        scene.Card("plain", ink, "$model 1");
        scene.Card("patterned", ink, "$model 1 $detail ink/grain $detailblendmode 0");
        var plain = scene.Resolve("plain");
        var grain = scene.Resolve("patterned", 1);
        Assert.Empty(plain.Warnings);
        Assert.Empty(grain.Warnings);
        using var warp = Warp();
        var control = Render(warp, Crate, Quad(plain));
        var detailed = Render(warp, Crate, Quad(grain));
        control.Expect(64, 48, 0xa06020);
        Assert.Equal(control.Rgba.Span, detailed.Rgba.Span);
    }

    [Theory]
    [InlineData("UnlitGeneric")]
    [InlineData("VertexLitGeneric")]
    public void DetailModeZeroUsesTheShaderSpecificModelPath(string shader)
    {
        using var scene = new MaterialFixture();
        scene.Texture("detail", Vtf.Solid(0, 128, 255));
        scene.Card("paper", Vtf.Solid(160, 96, 32), "$detail ink/detail $detailblendfactor 1", shader);
        var material = scene.Resolve("paper");
        Assert.Empty(material.Warnings);
        using var warp = Warp();
        var pixels = Render(warp, Crate with { Color = new(.7f) }, Quad(material));
        // Both HLMVs preserve the unlit base regardless of the model flag.
        // On the lit path unit irradiance isolates the (0, 256/255, 2) multiplier.
        uint modulated = 0x006000 | (Shaded(2) & 255);
        pixels.Expect(64, 48, shader == "UnlitGeneric" ? 0xa06020u : modulated);
    }

    [Fact]
    public void UnlitEnvironmentUsesTheSuppliedCubeAndLinearRgbMask()
    {
        using var scene = new MaterialFixture();
        scene.Texture("mask", Vtf.Solid(0, 128, 255));
        scene.Card("mirror", Vtf.Solid(0, 0, 0), "$envmap env_cubemap $envmapmask ink/mask");
        var material = scene.Resolve("mirror");
        Assert.Empty(material.Warnings);
        using var warp = Warp();
        Pixels Reflect(byte intensity)
        {
            Texture face = new(1, 1, new byte[] { intensity, intensity, intensity, 255 }, true);
            return Render(warp, Crate with { Environment = Enumerable.Repeat(face, 6).ToArray() }, Quad(material));
        }
        Reflect(0).Expect(64, 48, 0);
        Reflect(255).Expect(64, 48, 0x00bcff); // linear 128/255 encodes to sRGB 188
    }

    [Fact]
    public void NamedVtfCubeSuppliesReflectionsWithoutAPreviewEnvironment()
    {
        using var scene = new MaterialFixture();
        // Pre-7.5 with firstFrame 0 has six faces and a legacy sphere-map image.
        byte[] faces = Enumerable.Repeat(new byte[] { 0, 160, 0, 255 }, 6).SelectMany(x => x).ToArray();
        scene.Texture("studio", Vtf.Image([.. faces, 255, 0, 0, 255], flags: Vtf.EnvMap));
        scene.Card("mirror", Vtf.Solid(0, 0, 0), "$envmap ink/studio");
        var material = scene.Resolve("mirror");
        Assert.Empty(material.Warnings);
        using var warp = Warp();
        Render(warp, Crate, Quad(material)).Expect(64, 48, 0x00a000);
    }

    [Fact]
    public void MissingDetailIsDiagnosedWithoutDiscardingTheBaseMap()
    {
        using var scene = new MaterialFixture();
        scene.Card("paper", Vtf.Solid(160, 96, 32), "$detail ink/lost");
        var material = scene.Resolve("paper");
        Assert.Contains("materials/ink/lost.vtf", material.Missing, StringComparer.OrdinalIgnoreCase);
        Assert.Contains(material.Warnings, w => w.Code == "material_incomplete");
        Assert.DoesNotContain(material.Warnings, w => w.Code == "material_fallback");
        using var warp = Warp();
        Render(warp, Crate, Quad(material)).Expect(64, 48, 0xa06020);
    }

    [Fact]
    public void VtfPointAndClampAndVmtTranslationAffectSampling()
    {
        using var scene = new MaterialFixture();
        byte[] row = [255, 0, 0, 255, 0, 255, 0, 255];
        scene.Card("wrap", Vtf.Image(row, width: 2, flags: Vtf.Point));
        scene.Card("edge", Vtf.Image(row, width: 2, flags: Vtf.Point | Vtf.ClampS));
        scene.Card("shift", Vtf.Image(row, width: 2, flags: Vtf.Point),
            """$basetexturetransform "center .5 .5 scale 1 1 rotate 0 translate .5 0" """);
        DrawMesh Sample(string name, int index, int x, float u)
        {
            var material = scene.Resolve(name, index);
            Assert.Empty(material.Warnings);
            var mesh = Card(material, x, Vector3.UnitX);
            return mesh with
            {
                Vertices = mesh.Vertices.ToArray().Select(v => v with { Uv = new(u, .5f) }).ToArray()
            };
        }
        using var warp = Warp();
        var pixels = Render(warp, Crate, Sample("wrap", 0, 40, 1.4f), Sample("edge", 1, 64, 1.4f),
            Sample("shift", 2, 88, .4f));
        pixels.Expect(40, 48, 0xff0000);
        pixels.Expect(64, 48, 0x00ff00);
        pixels.Expect(88, 48, 0x00ff00);
    }

    [Fact]
    public void MinificationUsesTheStoredMipRatherThanARegeneratedAverage()
    {
        using var scene = new MaterialFixture();
        // Two red texels at full resolution, an independently authored green mip.
        scene.Card("mipped", Vtf.Image([0, 255, 0, 255, 255, 0, 0, 255, 255, 0, 0, 255],
            width: 2, mips: 2));
        var mesh = Quad(scene.Resolve("mipped"));
        using var warp = Warp();
        Render(warp, Crate, mesh).Expect(64, 48, 0xff0000);
        // 64 repeats across 64 pixels gives two texels per pixel (LOD 1).
        var vertices = mesh.Vertices.ToArray().Select(v => v with { Uv = new(v.Uv.X * 64, .5f) }).ToArray();
        Render(warp, Crate, mesh with { Vertices = vertices }).Expect(64, 48, 0x00ff00);
    }

    [Fact]
    public void ColorAndColor2ModulateTheLitBase()
    {
        using var scene = new MaterialFixture();
        scene.Card("tint", Vtf.Solid(160, 96, 32), """
            "$color" "[0 1 1]"
            "$color2" "{255 255 0}"
            """, "VertexLitGeneric");
        var material = scene.Resolve("tint");
        Assert.Empty(material.Warnings);
        using var warp = Warp();
        var pixels = Render(warp, Crate, Quad(material));
        pixels.Expect(64, 48, Shaded(1.3) & 0x00ff00);
    }
}

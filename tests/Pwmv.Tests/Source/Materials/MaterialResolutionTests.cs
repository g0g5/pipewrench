using System.Numerics;
using System.Text;
using Pwmv.Core.Contracts;
using Pwmv.Core.Source.Materials;
using static Pwmv.Tests.Source.Materials.MaterialFixture;

namespace Pwmv.Tests.Source.Materials;

public sealed class MaterialResolutionTests
{
    [Theory]
    [InlineData("VertexLitGeneric")]
    [InlineData("UnlitGeneric")]
    public void FirstMatchingDirectoryWinsAndUnspecifiedStateIsNeutral(string shader)
    {
        using var scene = new MaterialFixture();
        scene.Card("Page", Vtf.Solid(30, 80, 120), shader: shader);
        scene.Files.Add("materials/other/page.vmt", Encoding.UTF8.GetBytes("WrongShader { }"));

        var material = scene.Resolve("pAge", 5, ["models/missing/", @"models\CARDS\", "other/"]);
        Assert.Equal("pAge", material.Name);
        Assert.Equal(5, material.Index);
        Assert.Equal(shader, material.Shader);
        Assert.False(string.IsNullOrWhiteSpace(material.Program));
        Assert.Equal(Vector4.One, material.Tint);
        Assert.Equal(BlendMode.Opaque, material.Blend);
        Assert.False(material.DoubleSided);
        Assert.Equal(new byte[] { 30, 80, 120, 255 }, Albedo(material).Rgba.ToArray());
        scene.Files.AssertClosed();
    }

    [Fact]
    public void CacheKeepsLodNamesDistinctAtTheSameIndexAndAvoidsReopening()
    {
        using var scene = new MaterialFixture();
        scene.Card("fine", Vtf.Solid(192, 0, 0));
        scene.Card("coarse", Vtf.Solid(0, 0, 156));
        var fine = scene.Resolve("fine", 6);
        var coarse = scene.Resolve("coarse", 6);
        int reads = scene.Files.Streams.Count;
        var again = scene.Resolve("fine", 6);

        Assert.Equal(reads, scene.Files.Streams.Count);
        Assert.Equal("coarse", coarse.Name);
        Assert.Equal(6, coarse.Index);
        Assert.Equal(new byte[] { 0, 0, 156, 255 }, Albedo(coarse).Rgba.ToArray());
        foreach (var m in new[] { fine, again })
            Assert.Equal(new byte[] { 192, 0, 0, 255 }, Albedo(m).Rgba.ToArray());
        Assert.Equal(7, scene.Resolve("fine", 7).Index);
        scene.Files.AssertClosed();
    }

    [Fact]
    public void NestedPatchOnlyReplacesExistingKeysAndInsertsMissingKeys()
    {
        using var scene = new MaterialFixture();
        scene.Card("base", Vtf.Solid(90, 0, 0), "$nocull 0", "VertexLitGeneric");
        scene.Texture("replacement", Vtf.Solid(0, 180, 0));
        scene.Vmt("inner", """
            "Patch"
            {
                "include" "materials/models/cards/base.vmt"
                // Insert must not replace the existing $nocull.
                "insert" { "$nocull" "1" "$alphatest" "1" }
            }
            """);
        scene.Vmt("outer", """
            Patch
            {
                include "materials/models/cards/inner.vmt"
                replace { "$BaseTexture" "ink/replacement" "$additive" 1 }
                insert { "$alphatestreference" "0.625" }
            }
            """);
        var material = scene.Resolve("outer");
        Assert.Equal("VertexLitGeneric", material.Shader);
        Assert.Equal("outer", material.Name);
        Assert.False(material.DoubleSided);
        Assert.Equal(BlendMode.Masked, material.Blend);
        Assert.Equal(.625f, material.AlphaCutoff, 5);
        Assert.Equal(new byte[] { 0, 180, 0, 255 }, Albedo(material).Rgba.ToArray());
        var original = scene.Resolve("base", 1);
        Assert.Equal(BlendMode.Opaque, original.Blend);
        Assert.Equal(new byte[] { 90, 0, 0, 255 }, Albedo(original).Rgba.ToArray());
    }

    [Theory]
    [InlineData("sdk2013sp")]
    [InlineData("sdk2013mp")]
    public void Dx9ConditionAddsActiveKeysAndIgnoresInactiveDependencies(string baseline)
    {
        using var scene = new MaterialFixture(baseline);
        scene.Texture("active", Vtf.Solid(25, 50, 75));
        scene.Vmt("branch", """
            "UnlitGeneric"
            {
                ">=DX90" { "$BASETEXTURE" "ink/active" "$NoCull" "1" }
                "<DX90"  { "$basetexture" "ink/absent" "$additive" 1 "$unimplemented" 1 }
            }
            """);
        var material = scene.Resolve("branch");
        Assert.Equal(new byte[] { 25, 50, 75, 255 }, Albedo(material).Rgba.ToArray());
        Assert.True(material.DoubleSided);
        Assert.Equal(BlendMode.Opaque, material.Blend);
    }

    [Fact]
    public void PcIgnoresXbox360TransferOverridesWithoutWarnings()
    {
        using var scene = new MaterialFixture();
        scene.Card("glow", Vtf.Solid(40, 80, 120), "360?$gammaColorRead 1 360?$linearWrite 1");
        Assert.Equal(new byte[] { 40, 80, 120, 255 }, Albedo(scene.Resolve("glow")).Rgba.ToArray());
    }

    [Fact]
    public void LdrKeepsTheDx9OverrideButExcludesTheHdrOnlyMask()
    {
        using var scene = new MaterialFixture();
        scene.Card("paint", Vtf.Solid(1, 2, 3), """
            $basealphaenvmapmask 1
            VertexLitGeneric_HDR_dx9 { $normalmapalphaenvmapmask 1 }
            VertexLitGeneric_DX9 { $envmaptint "[.2 .3 .4]" }
            """, "VertexLitGeneric");
        // Check the actual selected fields independently of support for lit reflections.
        var doc = new Vmt(path => scene.Files.Files[path], "sdk2013mp", default)
            .Read(scene.Files.Files["materials/models/cards/paint.vmt"]);
        Assert.Equal("1", doc.Get("$basealphaenvmapmask"));
        Assert.Equal("[.2 .3 .4]", doc.Get("$envmaptint"));
        Assert.Null(doc.Get("$normalmapalphaenvmapmask"));
    }

    [Theory]
    [InlineData("VertexLitGeneric", "VertexLitGeneric_HDR_DX9")]
    [InlineData("UnlitGeneric", "VertexLitGeneric_DX9")]
    public void InactiveShaderOverrideCannotReplaceAValidBaseTexture(string shader, string inactive)
    {
        using var scene = new MaterialFixture();
        scene.Card("ink", Vtf.Solid(11, 22, 33), $"{inactive} {{ $basetexture ink/missing }}", shader);
        var material = scene.Resolve("ink");
        Assert.Equal(shader, material.Shader);
        Assert.Equal(new byte[] { 11, 22, 33, 255 }, Albedo(material).Rgba.ToArray());
    }

    [Fact]
    public void MissingBaseStillReportsAllMissingMapsAndRecognizesSupportedKeys()
    {
        using var scene = new MaterialFixture();
        scene.Vmt("missing", """
            UnlitGeneric
            {
                $basetexture ink/base
                $detail ink/grain
                $envmap ink/sky
                $envmapmask ink/mask
                $nocull 1
            }
            """);
        var material = scene.Resolve("missing");
        Assert.Equal(BlendMode.Opaque, material.Blend);
        Assert.Equal("material_fallback", Assert.Single(material.Warnings).Code);
        Assert.Equal(new[] { "materials/ink/base.vtf", "materials/ink/grain.vtf",
            "materials/ink/mask.vtf", "materials/ink/sky.vtf" }, material.Missing.Order(StringComparer.Ordinal));
        Assert.Empty(material.Unsupported);
    }

    [Fact]
    public void UnterminatedShaderBlockRetainsRecognizableShaderInFallback()
    {
        using var scene = new MaterialFixture();
        scene.Texture("valid", Vtf.Solid(1, 2, 3));
        scene.Vmt("broken", "UnlitGeneric { $basetexture ink/valid");
        var material = scene.Resolve("broken");
        Assert.Equal("material_fallback", Assert.Single(material.Warnings).Code);
        Assert.Equal("UnlitGeneric", material.Shader);
    }

    [Fact]
    public void UnknownParametersAndEntityProxyAreReportedWithoutLosingSupportedState()
    {
        using var scene = new MaterialFixture();
        scene.Card("partial", Vtf.Solid(15, 50, 95), """
            "$nocull" 1
            "$unknownFirst" 1
            "$unknownSecond" 2
            Proxies { EntityRandom { resultVar "$alpha" } }
            """, "VertexLitGeneric");
        var material = scene.Resolve("partial");
        Assert.Equal("VertexLitGeneric", material.Shader);
        Assert.True(material.DoubleSided);
        Assert.Equal(1, material.Tint.W);
        Assert.Empty(material.Missing);
        Assert.Contains("$unknownFirst", material.Unsupported, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("$unknownSecond", material.Unsupported, StringComparer.OrdinalIgnoreCase);
        Assert.Contains(material.Unsupported, item => item.Contains("EntityRandom", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(material.Warnings, w => w.Code == "material_incomplete");
        Assert.DoesNotContain(material.Warnings, w => w.Code == "material_fallback");
        Assert.Equal(new byte[] { 15, 50, 95, 255 }, material.Textures[0].Rgba.ToArray());
    }

    [Theory]
    [InlineData("bad", "VertexLitGeneric { $basetexture", null)]
    [InlineData("empty", "VertexLitGeneric { $nocull 1 }", null)]
    [InlineData("lost", "UnlitGeneric { $basetexture ink/gone }", "materials/ink/gone.vtf")]
    [InlineData("broken", "Patch { include materials/models/cards/gone.vmt }", "materials/models/cards/gone.vmt")]
    [InlineData("cycle", "Patch { include materials/models/cards/link.vmt }", null)]
    public void BrokenInputsFallBackLocallyAndReleaseStreams(string name, string text, string? missing)
    {
        using var scene = new MaterialFixture();
        scene.Vmt(name, text);
        scene.Vmt("link", "Patch { include materials/models/cards/cycle.vmt }");
        scene.Card("good", Vtf.Solid(3, 5, 7));
        var bad = scene.Resolve(name);
        Assert.Equal(BlendMode.Opaque, bad.Blend);
        Assert.Contains(bad.Warnings, w => w.Code == "material_fallback" && !string.IsNullOrWhiteSpace(w.Message));
        if (missing != null) Assert.Contains(missing, bad.Missing, StringComparer.OrdinalIgnoreCase);
        Assert.Equal(new byte[] { 3, 5, 7, 255 }, Albedo(scene.Resolve("good", 1)).Rgba.ToArray());
        scene.Files.AssertClosed();
    }

    [Fact]
    public void CancellationIsNotCachedAsFallback()
    {
        using var scene = new MaterialFixture();
        scene.Card("page", Vtf.Solid(54, 43, 32));
        scene.Card("other", Vtf.Solid(1, 2, 3));
        _ = scene.Resolve("other", 1);
        Assert.ThrowsAny<OperationCanceledException>(() => scene.Resolve("page", token: new(true)));
        Assert.Equal(new byte[] { 54, 43, 32, 255 }, Albedo(scene.Resolve("page")).Rgba.ToArray());
    }

    [Fact]
    public void MissingMaterialReportsItsVirtualPathAndKeepsTheModelIndex()
    {
        using var scene = new MaterialFixture();
        var material = scene.Resolve("absent", 17);
        Assert.Equal(17, material.Index);
        Assert.Equal("absent", material.Name);
        Assert.Equal(BlendMode.Opaque, material.Blend);
        Assert.Contains("materials/models/cards/absent.vmt", material.Missing, StringComparer.OrdinalIgnoreCase);
        Assert.Contains(material.Warnings, w => w.Code == "material_fallback");
    }
}

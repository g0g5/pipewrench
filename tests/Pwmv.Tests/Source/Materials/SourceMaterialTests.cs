using System.Buffers.Binary;
using System.Numerics;
using Pwmv.Core.Contracts;
using Pwmv.Core.Source.Materials;
using static Pwmv.Tests.Source.Materials.MaterialFixture;

namespace Pwmv.Tests.Source.Materials;

public sealed class SourceMaterialTests
{
    [Fact]
    public void MetadataReportsActualResourcesWithoutGpuAtlasesOrPlaceholderTextures()
    {
        using var scene = new MaterialFixture();
        var loader = new SourceMaterials(scene.Files, "sdk2013mp");
        scene.Card("panel", Vtf.Image(new byte[24], width: 2, frames: 2, mips: 2),
            "$envmap ink/room $envmapframe 1");
        var cube = Vtf.Image(new byte[48], frames: 2, flags: Vtf.EnvMap);
        BinaryPrimitives.WriteInt16LittleEndian(cube.AsSpan(26), -1);
        scene.Texture("room", cube);

        var m = loader.Resolve(4, "panel", ["models/cards"], default);
        Assert.Empty(m.Warnings);
        Assert.Collection(loader.Describe(m),
            image => Assert.Equal(new SourceTextureInfo("materials/ink/panel.vtf", 2, 1, 0, 2, 2, true, false), image),
            image => Assert.Equal(new SourceTextureInfo("materials/ink/room.vtf", 1, 1,
                Vtf.EnvMap | 0x100, 2, 1, true, true), image));
        Assert.Empty(loader.Describe(loader.Resolve(5, "absent", ["models/cards"], default)));
        Assert.Same(m, loader.Resolve(4, "panel", ["models/cards"], default));
        Assert.ThrowsAny<OperationCanceledException>(() => loader.Resolve(4, "panel", ["models/cards"], new(true)));
        scene.Files.AssertClosed();
    }

    [Fact]
    public void ConditionsAndNestedPatchUseOnlyActiveBranchesAndDoNotModifyParent()
    {
        using var scene = new MaterialFixture();
        scene.Texture("good", Vtf.Solid(5, 6, 7));
        scene.Vmt("parent", """
            UnlitGeneric
            {
                "$basetexture" "ink/missing"
                "$nocull" 1 [!$WIN32]
                "UnlitGeneric_DX8" { "$additive" 1 }
                "DX9" { "ldr?$BaseTexture" "ink\\good" "hdr?$BaseTexture" "ink/wrong" }
                "Proxies" { "LinearRamp" { resultVar "$alpha" initialValue .75 } }
            }
            """);
        scene.Vmt("patch", """
            Patch
            {
                include models/cards/parent
                replace { Proxies { LinearRamp { initialValue ".25" } } }
            }
            """);
        var patch = scene.Resolve("patch");
        Assert.Equal(BlendMode.Alpha, patch.Blend);
        Assert.False(patch.DoubleSided);
        Assert.Equal(.25f, patch.Tint.W);
        Assert.Equal(new byte[] { 5, 6, 7, 255 }, Albedo(patch).Rgba.ToArray());
        Assert.Equal(.75f, scene.Resolve("parent").Tint.W);
    }

    [Fact]
    public void RepeatedTimeProxiesRunInOrderAtTimeZero()
    {
        using var scene = new MaterialFixture();
        scene.Card("paint", Vtf.Solid(11, 12, 13), """
            Proxies
            {
                Sine { resultVar "$tmp" sinePeriod 1 timeOffset .25 sineMin .2 sineMax .8 }
                Add { srcVar1 "$tmp" srcVar2 .3 resultVar "$alpha" }
                Sine { resultVar "$color[1]" sinePeriod 1 timeOffset .25 }
            }
            """);
        var paint = scene.Resolve("paint");
        Assert.Empty(paint.Warnings);
        Assert.Equal(new Vector4(1, 0, 1, .5f), paint.Tint);
        Assert.Equal(BlendMode.Alpha, paint.Blend);
    }

    [Fact]
    public void DiagnosticsDistinguishBrokenOptionalImagesFromMissingAndDeferredMaps()
    {
        using var scene = new MaterialFixture();
        scene.Texture("broken", [0, 1, 2]);
        scene.Card("panel", Vtf.Solid(15, 25, 30), "$detail ink/broken $envmap ink/missing");
        scene.Card("lit", Vtf.Solid(10, 11, 12), "$bumpmap ink/lost $phong 1", "VertexLitGeneric");
        var panel = scene.Resolve("panel");
        Assert.Equal("materials/ink/missing.vtf", Assert.Single(panel.Missing));
        Assert.Equal("material_incomplete", Assert.Single(panel.Warnings).Code);
        Assert.Contains("ink/broken.vtf", panel.Warnings[0].Message);
        var lit = scene.Resolve("lit", 1);
        Assert.Equal("materials/ink/lost.vtf", Assert.Single(lit.Missing));
        Assert.Contains("$phong", lit.Unsupported);
        Assert.Contains("$bumpmap", lit.Unsupported);
        Assert.Equal("material_incomplete", Assert.Single(lit.Warnings).Code);
    }

    [Theory]
    [InlineData(1, "08060402", "02040608")]
    [InlineData(2, "FAE10A", "FAE10AFF")]
    [InlineData(3, "0AE1FA", "FAE10AFF")]
    [InlineData(4, "1F00", "FF0000FF")]
    [InlineData(5, "1A", "1A1A1AFF")]
    [InlineData(6, "1ABC", "1A1A1ABC")]
    [InlineData(8, "68", "FFFFFF68")]
    [InlineData(9, "0000FF", "00000000")]
    [InlineData(10, "FF0000", "00000000")]
    [InlineData(11, "08020406", "02040608")]
    [InlineData(16, "06040200", "020406FF")]
    [InlineData(17, "00F8", "FF0000FF")]
    [InlineData(18, "1F00", "0000FFFF")]
    [InlineData(19, "2143", "33221144")]
    [InlineData(21, "1F00", "0000FF00")]
    [InlineData(24, "003C00000038003C", "FF0080FF")]
    [InlineData(25, "FFFF00008080FFFF", "FF0080FF")]
    [InlineData(27, "0000803F", "FF0000FF")]
    [InlineData(28, "0000803F000000000000003F", "FF0080FF")]
    [InlineData(29, "0000803F000000000000003F0000803F", "FF0080FF")]
    [InlineData(37, "FF000000000000008000000000000000", "FF8000FF")]
    [InlineData(38, "6100000000000000", "610000FF")]
    public void DecodesOtherPcImageFormats(int format, string payload, string rgba)
    {
        using var scene = new MaterialFixture();
        scene.Card("pixel", Vtf.Image(Convert.FromHexString(payload), format));
        Assert.Equal(Convert.FromHexString(rgba), Albedo(scene.Resolve("pixel")).Rgba.ToArray());
    }

    [Fact]
    public void Bc1TransparentSelectorsAndClippedEdgeBlocksRetainTheCorrectStride()
    {
        using var scene = new MaterialFixture();
        byte[] left = [0, 0, 255, 255, 255, 0, 0, 0];
        byte[] right = [0, 248, 0, 0, 0, 0, 0, 0];
        scene.Card("npot", Vtf.Image([.. left, .. right], 20, width: 5, height: 2));
        var rgba = Albedo(scene.Resolve("npot")).Rgba;
        Assert.Equal(40, rgba.Length);
        Assert.Equal(new byte[16], rgba[..16].ToArray());
        Assert.Equal(new byte[] { 255, 0, 0, 255, 0, 0, 0, 255 }, rgba[16..24].ToArray());
        Assert.Equal(new byte[] { 255, 0, 0, 255 }, rgba[36..].ToArray());
    }

    [Theory]
    [InlineData(56, 255)]
    [InlineData(63, 2)]
    [InlineData(68, 99)]
    [InlineData(91, 2)]
    [InlineData(92, 0)]
    public void HeaderFailuresAreLocalEvenWhenThePayloadLooksValid(int offset, byte value)
    {
        using var scene = new MaterialFixture();
        byte[] bytes = Vtf.Solid(1, 2, 3);
        bytes[offset] = value;
        scene.Card("broken", bytes);
        var material = scene.Resolve("broken");
        Assert.Equal("material_fallback", Assert.Single(material.Warnings).Code);
        scene.Files.AssertClosed();
    }

    [Fact]
    public void NestedPatchesUseTheFinalShaderForEveryEditAndSkipInactiveIncludes()
    {
        using var scene = new MaterialFixture();
        scene.Card("parent", Vtf.Solid(5, 6, 7), shader: "VertexLitGeneric");
        scene.Texture("replacement", Vtf.Solid(10, 11, 12));
        scene.Vmt("inner", """
            Patch
            {
                include models/cards/parent
                insert
                {
                    vertexlitgeneric_LDR_DX9 { $nocull 1 }
                    UnlitGeneric_DX9 { #base models/cards/missing }
                }
            }
            """);
        scene.Vmt("outer", """
            Patch
            {
                include models/cards/inner
                pc?replace
                {
                    VertexLitGeneric_DX9 { $basetexture ink/replacement }
                    VertexLitGeneric_HDR_DX9 { #include models/cards/missing }
                }
            }
            """);

        var material = scene.Resolve("outer");
        Assert.Equal("VertexLitGeneric", material.Shader);
        Assert.True(material.DoubleSided);
        Assert.Equal(new byte[] { 10, 11, 12, 255 }, Albedo(material).Rgba.ToArray());
        var parent = scene.Resolve("parent", 1);
        Assert.False(parent.DoubleSided);
        Assert.Equal(new byte[] { 5, 6, 7, 255 }, Albedo(parent).Rgba.ToArray());
        scene.Files.AssertClosed();
    }

    [Fact]
    public void OnlyActiveCompoundBlocksCanOpenIncludedMaterials()
    {
        using var scene = new MaterialFixture();
        scene.Card("base", Vtf.Solid(5, 6, 7));
        scene.Vmt("filtered", """
            UnlitGeneric
            {
                UnlitGeneric_PC_LDR_DX9_20b { #base models/cards/base }
                UnlitGeneric_360_DX9 { #include models/cards/missing }
                pc { #include models/cards/missing } [!$WIN32]
                <DX90 { #base models/cards/missing }
                !360?$nocull 1
            }
            """);
        var material = scene.Resolve("filtered");
        Assert.True(material.DoubleSided);
        Assert.Equal(new byte[] { 5, 6, 7, 255 }, Albedo(material).Rgba.ToArray());
        scene.Files.AssertClosed();
    }

    [Fact]
    public void ProxyWithNoSourceKeepsItsDestinationAndReportsTheFailure()
    {
        using var scene = new MaterialFixture();
        scene.Card("panel", Vtf.Solid(1, 2, 3), "$alpha .4 Proxies { Equals { resultVar $alpha } }");
        var material = scene.Resolve("panel");
        Assert.Equal(.4f, material.Tint.W);
        Assert.Equal("Proxies/Equals", Assert.Single(material.Unsupported));
        Assert.Equal("material_incomplete", Assert.Single(material.Warnings).Code);
    }

    [Theory]
    [InlineData(96, 100, true)]
    [InlineData(100, 96, true)]
    [InlineData(104, 96, false)]
    [InlineData(96, 104, false)]
    public void ThumbnailAndImageCanAppearInEitherOrderButMustNotIntersect(int thumbnail, int image, bool overlap)
    {
        using var scene = new MaterialFixture();
        byte[] file = Vtf.Image(new byte[8], Vtf.Dxt1);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(84), thumbnail);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(92), image);
        scene.Card("texture", file);
        var material = scene.Resolve("texture");
        if (overlap) Assert.Equal("material_fallback", Assert.Single(material.Warnings).Code);
        else Assert.Equal(4, Albedo(material).Rgba.Length);
    }

    [Fact]
    public void OptionalMapWithoutItsPrerequisiteDoesNotBindOrLoseItsDiagnostics()
    {
        using var scene = new MaterialFixture();
        scene.Texture("present", Vtf.Solid(1, 2, 3));
        scene.Vmt("broken", """
            UnlitGeneric
            {
                $basetexture ink/missing $envmap ink/sky $envmapmask ink/present
                $detail ink/missing $alpha .3 $mystery 1
            }
            """);
        var loader = new SourceMaterials(scene.Files, "sdk2013mp");
        var material = loader.Resolve(2, "broken", ["models/cards"], default);
        Assert.Equal("material_fallback", Assert.Single(material.Warnings).Code);
        Assert.Equal("$mystery", Assert.Single(material.Unsupported));
        Assert.Equal(new[] { "materials/ink/missing.vtf", "materials/ink/sky.vtf" }, material.Missing);
        Assert.Empty(loader.Describe(material));
        Assert.Single(scene.Files.Streams);
    }

    [Fact]
    public void UnsafePathsNeverLeaveTheVirtualMaterialTree()
    {
        using var scene = new MaterialFixture();
        scene.Vmt("escape", "UnlitGeneric { $basetexture ../outside }");
        scene.Files.Add("materials/../outside.vtf", Vtf.Solid(1, 2, 3));
        Assert.Equal("material_fallback", Assert.Single(scene.Resolve("escape").Warnings).Code);
        Assert.Single(scene.Files.Streams);
    }
}

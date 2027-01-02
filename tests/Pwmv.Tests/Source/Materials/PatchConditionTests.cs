using static Pwmv.Tests.Rendering.RenderFixture;

namespace Pwmv.Tests.Source.Materials;

public sealed class PatchConditionTests
{
    [Theory]
    [InlineData("DX9", true)]
    [InlineData("UnlitGeneric_DX9", true)]
    [InlineData("VertexLitGeneric_DX9", false)]
    [InlineData("UnlitGeneric_HDR_DX9", false)]
    [InlineData("UnlitGeneric_360_DX9", false)]
    public void InsertSelectsFlagsUsingTheIncludedShader(string condition, bool active)
    {
        using var scene = new MaterialFixture();
        scene.Card("parent", Vtf.Solid(120, 60, 30));
        scene.Vmt("child", $$"""
            Patch
            {
                include models/cards/parent
                insert { {{condition}} { $nocull 1 } }
            }
            """);
        var child = scene.Resolve("child");
        Assert.Equal("UnlitGeneric", child.Shader);
        Assert.Empty(child.Warnings);
        Assert.Equal(active, child.DoubleSided);
        Assert.False(scene.Resolve("parent", 1).DoubleSided);
    }

    [Fact]
    public void QualifiedInsertCanSupplyTheMissingBaseTexture()
    {
        using var scene = new MaterialFixture();
        scene.Texture("added", Vtf.Solid(120, 60, 30));
        scene.Vmt("parent", "UnlitGeneric { $nocull 1 }");
        scene.Vmt("child", """
            Patch
            {
                include models/cards/parent
                insert { UnlitGeneric_DX9 { $basetexture ink/added } }
            }
            """);
        var child = scene.Resolve("child");
        Assert.Equal("UnlitGeneric", child.Shader);
        Assert.Empty(child.Warnings);
        Assert.True(child.DoubleSided);
        using var warp = Warp();
        warp.Draw(Shot(Quad(child))).Expect(64, 48, 0x783c1e);
    }

    [Theory]
    [InlineData("original", "DX9", 0x1e3c78)]
    [InlineData("original", "UnlitGeneric_DX9", 0x1e3c78)]
    [InlineData("missing", "UnlitGeneric_DX9", 0x1e3c78)]
    [InlineData("original", "VertexLitGeneric_DX9", 0x783c1e)]
    [InlineData("original", "UnlitGeneric_HDR_DX9", 0x783c1e)]
    [InlineData("original", "UnlitGeneric_360_DX9", 0x783c1e)]
    public void ReplaceSelectsTheBaseTextureBeforeLoadingDependencies(string parentMap, string condition, int rgb)
    {
        using var scene = new MaterialFixture();
        scene.Texture("original", Vtf.Solid(120, 60, 30));
        scene.Texture("replacement", Vtf.Solid(30, 60, 120));
        scene.Vmt("parent", $$"""UnlitGeneric { UnlitGeneric_DX9 { $basetexture ink/{{parentMap}} } }""");
        scene.Vmt("child", $$"""
            Patch
            {
                include materials/models/cards/parent.vmt
                replace { {{condition}} { $basetexture ink/replacement } }
            }
            """);
        var child = scene.Resolve("child");
        Assert.Equal("UnlitGeneric", child.Shader);
        Assert.Empty(child.Warnings);
        Assert.Empty(child.Missing);
        using var warp = Warp();
        warp.Draw(Shot(Quad(child))).Expect(64, 48, (uint)rgb);
    }
}

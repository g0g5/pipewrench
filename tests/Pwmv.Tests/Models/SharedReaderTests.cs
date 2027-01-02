using System.Text;
using Pipewrench.Assets.Studio;

namespace Pwmv.Tests.Models;

// These shared readers remain available to decompile independently of the viewer's versions.
public sealed class SharedReaderTests
{
    [Fact]
    public void Gold6RetainsItsOwnTriangleAndAnimationLayout()
    {
        using var stream = new BinaryReader(new MemoryStream(ModelFixtures.Gold6(), writable: false), Encoding.ASCII);
        var mdl = new SourceMdlFileData06();
        var reader = new SourceMdlFile06(stream, mdl);
        reader.ReadMdlHeader();
        reader.ReadBones();
        reader.ReadSequences();
        reader.ReadAnimations();
        reader.ReadBodyParts();
        reader.ReadTextures();
        Assert.Equal(6, mdl.version);
        var model = Assert.Single(Assert.Single(mdl.theBodyParts).theModels);
        Assert.Equal(3, Assert.Single(model.theMeshes).theVertexAndNormalIndexes.Count);
        Assert.Equal(3, Assert.Single(model.theModelDatas).theVertexes[2].y);
        var anim = Assert.Single(Assert.Single(mdl.theSequences).theAnimations);
        Assert.Equal(5, Assert.Single(anim.theRawBonePositions).position.x);
        Assert.Equal("blue.bmp", Assert.Single(mdl.theTextures).theFileName);
    }

    [Theory]
    [InlineData(54)]
    [InlineData(55)]
    [InlineData(56)]
    [InlineData(58)]
    [InlineData(59)]
    public void ExtendedVertexStridePreservesAllThreePositions(int version)
    {
        using var stream = new BinaryReader(new MemoryStream(ModelFixtures.Vvd(version), writable: false), Encoding.ASCII);
        var data = new SourceVvdFileData04();
        var reader = new SourceVvdFile04(stream, data);
        reader.ReadSourceVvdHeader();
        reader.ReadVertexes(version);
        Assert.Equal(3, data.theVertexes.Count);
        Assert.Equal(0, data.theVertexes[0].positionX);
        Assert.Equal(1.25, data.theVertexes[1].positionX);
        Assert.Equal(2, data.theVertexes[2].positionY);
    }
}

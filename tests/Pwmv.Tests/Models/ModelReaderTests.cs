using Pipewrench.Assets.Studio;
using ModelDocument = Pwmv.Core.Contracts.ModelDocument;
using Origin = Pwmv.Core.Contracts.Origin;
using static Pwmv.Tests.Models.ModelSet;

namespace Pwmv.Tests.Models;

public sealed class ModelReaderTests
{
    private static ModelDocument Read(ModelSet set)
    {
        var doc = Entry.Reader().Read(set.Root, set, default);
        set.AssertClosed();
        Assert.Equal(0, set.Disposals);
        Assert.Equal(set.Context, doc.Info.Context);
        Assert.Equal(set.Root.Origin, doc.Info.Origin);
        Assert.Equal(doc.Mdl.version, doc.Info.Version);
        return doc;
    }

    private static void Dependency(ModelDocument doc, string path, Origin? origin)
    {
        var dep = Assert.Single(doc.Info.Dependencies, d => path.Equals(d.Path, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(origin, dep.Origin);
        if (origin != null) Assert.Null(dep.Problem);
        else Assert.False(string.IsNullOrWhiteSpace(dep.Problem));
    }

    [Fact]
    public void Gold10ExposesGeometryTextureDataAndOriginalExternalGroup()
    {
        using var set = new ModelSet(Guard, ModelFixtures.Gold(), GoldContext);
        var texture = set.Add(Texture, StudioFile.Gold("guardT", "skin.bmp", textureOnly: true, red: 217));
        var group = set.Add(Group, StudioFile.SequenceGroup("guard"), new Origin(@"D:\other\guard01.mdl"));
        var doc = Read(set);
        Dependency(doc, Texture, texture.Origin);
        Dependency(doc, Group, group.Origin);
        var mdl = Assert.IsType<SourceMdlFileData10>(doc.Mdl);
        var part = Assert.Single(mdl.theBodyParts);
        Assert.Equal(1, part.@base);
        var model = Assert.Single(part.theModels);
        Assert.Equal(2, model.theVertexes[1].x);
        Assert.Equal(3, model.theVertexes[2].y);
        Assert.Equal(1, Assert.Single(model.theNormals).z);
        Assert.Equal(new[] { 0, 0, 0 }, model.theVertexBoneInfos);
        Assert.Equal(0, Assert.Single(model.theNormalBoneInfos));
        var strip = Assert.Single(Assert.Single(model.theMeshes).theStripsAndFans);
        Assert.True(strip.theFacesAreStoredAsTriangleStrips);
        Assert.Equal(new ushort[] { 0, 1, 2 }, strip.theVertexInfos.Select(v => v.vertexIndex));
        Assert.Equal(3, strip.theVertexInfos[1].s);
        Assert.Equal(2, strip.theVertexInfos[2].t);
        Assert.Equal(3.5, Assert.Single(mdl.theAttachments).attachmentPoint.y);
        Assert.Equal(8, Assert.Single(mdl.theHitboxes).boundingBoxMax.z);
        var skin = Assert.IsType<SourceMdlFileData10>(doc.TextureMdl);
        Assert.Equal(0, Assert.Single(Assert.Single(skin.theSkinFamilies)));
        var pixels = Assert.Single(skin.theTextures);
        Assert.Equal("skin.bmp", pixels.theFileName);
        Assert.Equal(16 + 768, pixels.theData.Count);
        Assert.Equal(15, pixels.theData[15]);
        Assert.Equal(217, pixels.theData[16]);

        var bone = Assert.Single(mdl.theBones);
        Assert.Equal(1.25, bone.position.x);
        Assert.Equal(.5, bone.positionScale.x);
        var seq = Assert.Single(mdl.theSequences);
        Assert.Equal(("idle", 2, 1, 24d), (seq.theName, seq.frameCount, seq.groupIndex, seq.fps));
        var external = Assert.IsType<SourceMdlFileData10>(Assert.Single(doc.SequenceGroups!).Value);
        Assert.True(doc.SequenceGroups!.ContainsKey(1));
        var samples = Assert.Single(external.theSequences[0].theAnimations).theAnimationValues[0];
        Assert.Equal(new short[] { 0x0202, 0, 4 }, samples.Select(s => s.value));
    }

    [Fact]
    public void IndependentModelsAreNotUsableGoldCompanions()
    {
        using var set = new ModelSet(Guard, ModelFixtures.Gold(), GoldContext);
        set.Add(Group, StudioFile.Gold("guard01", "shirt.bmp"));
        set.Add(ModelSet.Texture, StudioFile.Gold("guardT", "independent.bmp"));
        var doc = Read(set);
        Assert.Null(doc.TextureMdl);
        Assert.False(doc.SequenceGroups?.ContainsKey(1) == true);
        foreach (var path in new[] { Group, ModelSet.Texture })
            Assert.Contains(doc.Info.Dependencies, d => path.Equals(d.Path, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(d.Problem));
    }

    [Fact]
    public void Gold10LocalGroupAndEmbeddedSkinStayOnMainModel()
    {
        using var set = new ModelSet(Guard, ModelFixtures.GoldTwoBones(), GoldContext);
        var doc = Read(set);
        var mdl = Assert.IsType<SourceMdlFileData10>(doc.Mdl);
        var seq = Assert.Single(mdl.theSequences);
        Assert.Equal(0, seq.groupIndex);
        Assert.Equal(2, seq.theAnimations.Count);
        Assert.Equal(0, mdl.theBones[1].parentBoneIndex);
        var model = Assert.Single(Assert.Single(mdl.theBodyParts).theModels);
        Assert.Equal(new[] { 0, 0, 0 }, model.theVertexBoneInfos);
        Assert.Equal(1, Assert.Single(model.theNormalBoneInfos));
        Assert.Equal("coat.bmp", Assert.Single(mdl.theTextures).theFileName);
        Assert.Equal(0, Assert.Single(Assert.Single(mdl.theSkinFamilies)));
        Assert.Null(doc.TextureMdl);
        Assert.Empty(doc.SequenceGroups ?? new Dictionary<int, SourceMdlFileDataBase>());
        Assert.DoesNotContain(doc.Info.Dependencies, d => d.Problem != null);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void GoldMissingCompanionsPreserveMeshAndSequenceIndex(bool hasTexture, bool hasGroup)
    {
        using var set = new ModelSet(Guard, ModelFixtures.Gold(), GoldContext);
        if (hasTexture) set.Add(Texture, StudioFile.Gold("guardT", "skin.bmp", textureOnly: true));
        if (hasGroup) set.Add(Group, StudioFile.SequenceGroup("guard"));
        var doc = Read(set);
        var mdl = Assert.IsType<SourceMdlFileData10>(doc.Mdl);
        Assert.NotEmpty(mdl.theBodyParts[0].theModels[0].theMeshes);
        Assert.Equal(1, Assert.Single(mdl.theSequences).groupIndex);
        Assert.Equal(hasTexture, doc.TextureMdl != null);
        Assert.Equal(hasGroup, doc.SequenceGroups?.ContainsKey(1) == true);
        Dependency(doc, Texture, set.Files.GetValueOrDefault(Texture)?.Origin);
        Dependency(doc, Group, set.Files.GetValueOrDefault(Group)?.Origin);
    }

    [Theory]
    [InlineData(44, false)]
    [InlineData(45, false)]
    [InlineData(46, false)]
    [InlineData(47, false)]
    [InlineData(48, false)]
    [InlineData(49, false)]
    [InlineData(48, true)]
    public void SourceExposesSkinningAnimationAndBothLods(int version, bool external)
    {
        using var set = new ModelSet(Mug, ModelFixtures.Source(version, external), SourceContext);
        var vtx = set.Add(Vtx, ModelFixtures.Vtx());
        var vvd = set.Add(Vvd, ModelFixtures.Vvd(version), new Origin(@"D:\patch\models\demo\mug.vvd"));
        if (external) set.Add(Ani, ModelFixtures.Ani());
        var doc = Read(set);
        Assert.Equal(version, doc.Info.Version);
        Dependency(doc, Vtx, vtx.Origin);
        Dependency(doc, Vvd, vvd.Origin);
        if (external)
        {
            Dependency(doc, Ani, set.Files[Ani].Origin);
            Assert.NotNull(doc.Ani);
        }
        var mdl = Assert.IsType<SourceMdlFileData49>(doc.Mdl);
        var bone = Assert.Single(mdl.theBones);
        Assert.Equal("root", bone.theName);
        Assert.Equal(-1, bone.parentBoneIndex);
        Assert.Equal(1.5, bone.position.x);
        Assert.Equal(1, bone.quat.w);
        Assert.Equal(.25, bone.positionScale.x);
        Assert.Equal(-1.5, bone.poseToBoneColumn3.x);
        Assert.Equal(6.5, Assert.Single(mdl.theAttachments).localM14);
        Assert.Equal(7, Assert.Single(Assert.Single(mdl.theHitboxSets).theHitboxes).boundingBoxMax.z);
        var pose = Assert.Single(mdl.thePoseParamDescs);
        Assert.Equal(("aim", -15f, 30f), (pose.theName, pose.startingValue, pose.endingValue));
        var seq = Assert.Single(mdl.theSequenceDescs);
        Assert.Equal("idle", seq.theName);
        Assert.Equal(1, Assert.Single(seq.theBoneWeights));
        Assert.Equal(0, Assert.Single(seq.theAnimDescIndexes));
        var anim = Assert.Single(mdl.theAnimationDescs);
        Assert.Equal((2, 24f, external ? 1 : 0), (anim.frameCount, anim.fps, anim.animBlock));
        var channel = Assert.Single(Assert.Single(anim.theSectionsOfAnimations));
        Assert.Equal(0, channel.boneIndex);
        Assert.Equal(new short[] { 0x0202, -2, 6 }, channel.thePosV.theAnimXValues.Select(v => v.value));
        var model = Assert.Single(Assert.Single(mdl.theBodyParts).theModels);
        var mesh = Assert.Single(model.theMeshes);
        Assert.Equal(3, mesh.vertexCount);
        Assert.Equal(3, mesh.vertexData.lodVertexCount[1]);
        Assert.Equal(0, mdl.theSkinFamilies[0][mesh.materialIndex]);
        Assert.Equal("props/ceramic", Assert.Single(mdl.theTextures).thePathFileName.Replace('\\', '/'));
        Assert.Equal("lab", Assert.Single(mdl.theTexturePaths).TrimEnd('/', '\\'));

        var geometry = Assert.IsType<SourceVvdFileData04>(doc.Vvd);
        Assert.Equal(new[] { 2, 0 }, geometry.theFixups.Select(f => f.vertexIndex));
        Assert.Equal(1.25, geometry.theVertexes[1].positionX);
        Assert.Equal(2, geometry.theVertexes[2].positionY);
        var vertex = geometry.theVertexes[0];
        Assert.Equal(1, vertex.normalZ);
        Assert.Equal(.125, vertex.texCoordX);
        Assert.Equal(.375, vertex.texCoordY);
        Assert.Equal(1, vertex.boneWeight.boneCount);
        Assert.Equal(1, vertex.boneWeight.weight[0]);
        Assert.Equal(-1, geometry.theTangents[2].w);
        var topology = Assert.IsType<SourceVtxFileData07>(doc.Vtx);
        var levels = Assert.Single(Assert.Single(topology.theVtxBodyParts).theVtxModels).theVtxModelLods;
        Assert.Equal(2, levels.Count);
        Assert.Equal(15, levels[1].switchPoint);
        foreach (var level in levels)
        {
            var group = Assert.Single(Assert.Single(level.theVtxMeshes).theVtxStripGroups);
            Assert.Equal(3, Assert.Single(group.theVtxStrips).indexCount);
            Assert.Equal(new ushort[] { 0, 1, 2 }, group.theVtxIndexes);
            Assert.Equal(new ushort[] { 0, 1, 2 }, group.theVtxVertexes.Select(v => v.originalMeshVertexIndex));
        }
        Assert.Equal("cheap", Assert.Single(topology.theVtxMaterialReplacementLists[1].theVtxMaterialReplacements).theName);
    }

    [Fact]
    public void SourceKeepsAnimationSectionsAndTerminalSample()
    {
        using var set = ModelSet.Source(ModelFixtures.SectionedSource());
        var mdl = Assert.IsType<SourceMdlFileData49>(Read(set).Mdl);
        var anim = Assert.Single(mdl.theAnimationDescs);
        Assert.Equal(3, anim.frameCount);
        Assert.Equal(2, anim.sectionFrameCount);
        Assert.Equal(new[] { 1056, 1080, 1104 }, anim.theSections.Select(s => s.animOffset));
        Assert.Equal(3, anim.theSectionsOfAnimations.Count);
        Assert.Equal(10, Assert.Single(anim.theSectionsOfAnimations[2]).thePosV.theAnimXValues[1].value);
    }

    [Fact]
    public void MissingAniPreservesTheReferencedBlockAndIndependentGeometry()
    {
        using var set = ModelSet.Source(ModelFixtures.Source(external: true));
        var doc = Read(set);
        Dependency(doc, Ani, null);
        Assert.Null(doc.Ani);
        var mdl = Assert.IsType<SourceMdlFileData49>(doc.Mdl);
        Assert.Equal(1, Assert.Single(mdl.theAnimationDescs).animBlock);
        Assert.Equal(0, Assert.Single(Assert.Single(mdl.theSequenceDescs).theAnimDescIndexes));
        Assert.NotEmpty(Assert.IsType<SourceVvdFileData04>(doc.Vvd).theVertexes);
        Assert.NotEmpty(Assert.IsType<SourceVtxFileData07>(doc.Vtx).theVtxBodyParts);
    }

    [Fact]
    public void RepeatedReadsDoNotReuseMutableStudioOrConversionState()
    {
        using var set = ModelSet.Source();
        var reader = Entry.Reader();
        var first = reader.Read(set.Root, set, default);
        var second = reader.Read(set.Root, set, default);
        Assert.NotSame(first.Mdl, second.Mdl);
        Assert.NotSame(first.Vvd, second.Vvd);
        Assert.NotSame(first.Vtx, second.Vtx);
        Assert.NotSame(Assert.IsType<SourceMdlFileData49>(first.Mdl).theBones[0],
            Assert.IsType<SourceMdlFileData49>(second.Mdl).theBones[0]);
        set.AssertClosed();
    }
}

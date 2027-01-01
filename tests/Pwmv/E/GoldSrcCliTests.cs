using Pipewrench.Assets.Studio;
using Pipewrench.Tests.Pwmv.A;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.E;

public sealed class GoldSrcCliTests
{
    [Fact]
    public async Task AnimatedPanelMovesInBothInspectedBonesAndDecodedPng()
    {
        var fixture = new GoldFile([new(0x00c700, Half: 1)]);
        fixture.Channel(0, 0, 1, 0x0202, -2, 2);
        using var files = new ModelFiles(fixture.Bytes());
        await files.Open();
        try
        {
            await files.Ok("set", "--view", "front", "--target", "0,0,0", "--distance", "8", "--fov", "90",
                "--background", "#14283C");
            // Horizontal focal length 64 px at distance 8 projects Y = +/-2 to 64 +/- 16.
            foreach (var (y, center, other) in new[] { (-2, 48, 80), (2, 80, 48) })
            {
                if (y > 0) await files.Ok("step", "--frames", "1");
                var bones = await files.Ok("inspect", "bones", "--filter", "ROOT");
                var root = Assert.Single(bones.GetProperty("items").EnumerateArray());
                Assert.Equal(y, root.GetProperty("toModel")[13].GetDouble());
                var shot = await files.Ok("shot", "--size", "128x128", "-o", $"panel {y}.png");
                Assert.Equal(bones.Revision(), shot.Revision());
                var image = PublishedImage.Read(shot.Image(128, 128));
                MaterialTests.Channels(image, center, "G");
                image.Expect(other, 64, 0x14283c);
                image.Expect(0, 0, 0x14283c);
            }
        }
        finally { await files.Close(); }
    }

    [Fact]
    public async Task MissingSkinAndAllGroupsProduceStaticWhitePreviewWithActionableDiagnostics()
    {
        using var files = ModelFiles.Guard(complete: false);
        var opened = await files.Open();
        try
        {
            var state = await files.Ok("state");
            var settings = state.GetProperty("settings");
            Assert.Equal("untextured", settings.GetProperty("mode").GetString());
            foreach (var name in new[] { "sequence", "frame", "skin" }) Assert.False(settings.TryGetProperty(name, out _));
            foreach (var result in new[] { opened, state, await files.Ok("shot") })
            foreach (var path in new[] { "guardT.mdl", "guard01.mdl" })
                Assert.Contains(result.GetProperty("warnings").EnumerateArray(), w =>
                    w.GetProperty("code").GetString() == "missing_dependency" && w.GetProperty("path").GetString() == path);
            var caps = (await files.Ok("capabilities")).GetProperty("features");
            foreach (var name in new[] { "skin", "sequence", "frame" })
                Assert.Equal("missing_dependency", caps.GetProperty(name).GetProperty("reason").GetString());
            foreach (string command in new[] { "set --skin 0", "set --mode textured", "set --sequence 0", "step", "sheet --frames 0,1" })
            {
                var error = (await files.Request(command.Split())).Error(1, "missing_dependency");
                Assert.Equal(command.Contains("--skin") || command.Contains("--mode") ? "guardT.mdl" : "guard01.mdl",
                    error.GetProperty("path").GetString());
                Assert.Equal(1, error.Revision());
            }
        }
        finally { await files.Close(); }
    }

    [Fact]
    public async Task MissingFirstSequencePreservesIndicesAndSelectsTheNextAvailableSequence()
    {
        var fixture = new GoldFile();
        fixture.ExternalFirst();
        using var files = new ModelFiles(fixture.Bytes());
        var opened = await files.Open();
        try
        {
            Assert.Equal(1, opened.GetProperty("settings").GetProperty("sequence").GetInt32());
            var rows = (await files.Ok("inspect", "sequences")).GetProperty("items");
            Assert.Equal(2, rows.GetArrayLength());
            Assert.Equal(0, rows[0].GetProperty("index").GetInt32());
            Assert.False(rows[0].GetProperty("available").GetBoolean());
            Assert.Equal("missing_dependency", rows[0].GetProperty("reason").GetString());
            Assert.Equal("guard01.mdl", rows[0].GetProperty("path").GetString());
            Assert.Equal(1, rows[1].GetProperty("index").GetInt32());
            Assert.True(rows[1].GetProperty("available").GetBoolean());
            Assert.Equal(2, rows[1].GetProperty("frameCount").GetInt32());
            Assert.Equal(1, rows[1].GetProperty("maxFrame").GetDouble());
            Assert.Equal(10, rows[1].GetProperty("fps").GetDouble());
            Assert.Equal(.1, rows[1].GetProperty("duration").GetDouble(), 5);
            Assert.True(rows[1].GetProperty("looping").GetBoolean());
            (await files.Request("set", "--sequence", "0")).Error(1, "missing_dependency");
            (await files.Request("set", "--frame", "1.1")).Error(2, "frame_out_of_range");
            Assert.Equal(2, (await files.Ok("step")).Revision());
        }
        finally { await files.Close(); }
    }

    [Fact]
    public void ReaderRetainsTheLastBlendLaneAndBothTriangleCommands()
    {
        var fixture = new GoldFile([new(), new(Flags: 0x60, Fan: true, Split: true)], blends: 9);
        fixture.Channel(8, 1, 2, 0x0202, -18, 19);
        using var files = new ModelFiles(fixture.Bytes());
        var doc = files.Read();
        Assert.Empty(doc.Info.Warnings);
        var mdl = Assert.IsType<SourceMdlFileData10>(doc.Mdl);
        var records = Assert.Single(mdl.theSequences).theAnimations;
        Assert.Equal(18, records.Count);
        Assert.Equal(new short[] { 0x0202, -18, 19 }, records[17].theAnimationValues[2].Select(word => word.value));
        var meshes = Assert.Single(Assert.Single(mdl.theBodyParts).theModels).theMeshes;
        Assert.True(Assert.Single(meshes[0].theStripsAndFans).theFacesAreStoredAsTriangleStrips);
        Assert.False(Assert.Single(meshes[1].theStripsAndFans).theFacesAreStoredAsTriangleStrips);
        Assert.Equal(0x60, mdl.theTextures[1].flags);
        Assert.Equal(255, mdl.theTextures[1].theData[0]);
        Assert.Equal(37, mdl.theTextures[1].theData[8]);
        Assert.Equal(new short[] { 1, 0 }, mdl.theSkinFamilies[1]);
    }

    [Fact]
    public void GuardReachesTheProductionReaderWithBothCompanions()
    {
        using var files = ModelFiles.Guard();
        var doc = files.Read();
        Assert.Empty(doc.Info.Warnings);
        Assert.IsType<SourceMdlFileData10>(doc.TextureMdl);
        var sequence = Assert.Single(Assert.IsType<SourceMdlFileData10>(doc.SequenceGroups![1]).theSequences);
        Assert.Equal(new short[] { 0x0202, 0, 4 }, Assert.Single(sequence.theAnimations)
            .theAnimationValues[0].Select(word => word.value));
    }

    [Fact]
    public async Task OpensExternalGroupAndInspectsTheCurrentRootAcrossProcesses()
    {
        using var files = ModelFiles.Guard();
        var opened = await files.Open();
        try
        {
            Assert.Equal("goldsrc-managed", opened.GetProperty("backend").GetString());
            Assert.Equal("hl25", opened.GetProperty("baseline").GetString());
            Assert.Empty(opened.GetProperty("warnings").EnumerateArray());
            Assert.Equal("textured", opened.GetProperty("settings").GetProperty("mode").GetString());
            opened.Image();
            await files.Ok("set", "--frame", "0.5");
            var bones = await files.Ok("inspect", "bones", "--filter", "OoT");
            Assert.Equal(2, bones.Revision());
            var root = Assert.Single(bones.GetProperty("items").EnumerateArray());
            Assert.Equal(0, root.GetProperty("index").GetInt32());
            Assert.Equal("root", root.GetProperty("name").GetString());
            Assert.Equal(2.25, root.GetProperty("toModel")[12].GetDouble(), 5);
        }
        finally { await files.Close(); }
    }
}

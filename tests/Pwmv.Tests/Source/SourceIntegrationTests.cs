using System.Numerics;
using Pwmv.Tests.Cli;
using Pwmv.Tests.Resources;
using Pwmv.Tests.Models;
using Pwmv.Cli;
using Pwmv.Core.Commands;
using Pwmv.Core.Contracts;
using Pwmv.Core.Models;
using Pwmv.Core.Rendering;
using static Pwmv.Tests.Models.ModelFixtures;
using static Pwmv.Tests.Source.Panels;

namespace Pwmv.Tests.Source;

public sealed class SourceIntegrationTests
{
    [Theory]
    [InlineData(48, 0)]
    [InlineData(49, 13)]
    public void ExtendedVtxRetainsBothStripGroupsRegardlessOfMdlVersion(int version, int padding)
    {
        var set = ModelSet.Source(ModelFixtures.Source(version));
        set.Add(ModelSet.Vtx, StudioFile.ExtendedVtx(padding));
        using var scene = SourceEntry.Load(set);
        var corners = SourceEntry.Corners(scene.Evaluate(scene.Initial, default));
        Assert.Equal(6, corners.Length);
        Assert.Equal(corners[..3], corners[3..]);
        Assert.Single(scene.Describe(scene.Initial).Lods);
    }

    [Fact]
    public void StripsUseTheirOwnIndexRangesAndKeepParityAcrossDegenerateConnectors()
    {
        const int group = 89, indices = group + 52, first = indices + 20, next = first + 27;
        var bytes = StudioFile.Vtx(lods: 1);
        Array.Resize(ref bytes, next + 27);
        Ints(bytes, group + 8, 10, 52, 2, first - group);
        // Skip the first two indices. The second strip contains one real triangle at odd parity.
        Shorts(bytes, indices, 1, 2, 0, 1, 2, 0, 0, 2, 1, 1);
        Array.Clear(bytes, first, 54);
        Ints(bytes, first, 3, 2, 3, 0);
        Ints(bytes, next, 5, 5, 3, 0);
        bytes[first + 18] = 1;
        bytes[next + 18] = 2;
        var files = ModelSet.Source(ModelFixtures.Source());
        files.Add(ModelSet.Vtx, bytes);
        using var scene = SourceEntry.Load(files);
        var corners = SourceEntry.Corners(scene.Evaluate(scene.Initial, default));
        Assert.Equal(6, corners.Length);
        for (int i = 0; i < 6; i += 3)
        {
            var a = corners[i].Position;
            Assert.Equal(new Vector3(0, 0, -2.5f),
                Vector3.Cross(corners[i + 1].Position - a, corners[i + 2].Position - a));
        }
    }

    [Fact]
    public void IncludedAnimationResolvesLocalIndicesAndStopsAtRootCycle()
    {
        var set = ModelSet.Source(ModelFixtures.Source(include: true));
        var included = ModelFixtures.Source(include: true);
        Ints(included, 232, 0, 0);
        Text(included, 1728, ModelSet.Mug);
        Text(included, 1332, "wave");
        Shorts(included, 1696 + 14, 14);
        set.Add("models/demo/actions.mdl", included);
        using var scene = SourceEntry.Load(set);
        var clips = scene.Describe(scene.Initial).Sequences;
        Assert.Equal(new[] { "idle", "wave" }, clips.Select(s => s.Item.Name));
        var frame = scene.Evaluate(scene.Initial with { Sequence = 1, Frame = 1 }, default);
        Assert.Equal(5, frame.Pose.Bones[0].ToModel.M41);
        Assert.Contains(scene.Info.Dependencies, d => d.Path == "models/demo/actions.mdl" && d.Origin != null);
        Assert.Equal(4, set.Streams.Count); // One root MDL, VVD, VTX and one included MDL.
        Assert.Single(scene.Inspect("poses", frame, default).Rows);
    }

    [Fact]
    public void MissingIncludeLeavesRootAnimationAndGeometryAvailable()
    {
        using var scene = SourceEntry.Load(ModelSet.Source(ModelFixtures.Source(include: true)));
        Assert.Contains(scene.Info.Warnings, w => w.Code == "missing_dependency" && w.Path == "models/demo/actions.mdl");
        var frame = scene.Evaluate(scene.Initial with { Frame = 1 }, default);
        Assert.Equal(3, frame.Pose.Bones[0].ToModel.M41);
        Assert.NotEmpty(frame.Meshes);
    }

    [Fact]
    public void DefaultBlendComputesCycleRateAndSamplesEachClipAtTheSamePhase()
    {
        const int anims = 1800, values = 2000, indices = 2050;
        var mdl = ModelFixtures.Source();
        Array.Resize(ref mdl, 2060);
        Ints(mdl, 76, mdl.Length);
        Ints(mdl, 180, 2, anims);
        for (int i = 0; i < 2; i++)
        {
            int a = anims + i * 100;
            mdl.AsSpan(640, 100).CopyTo(mdl.AsSpan(a));
            Ints(mdl, a, -a, 1332 - a);
            Float(mdl, a + 8, i == 0 ? 20 : 30);
            Ints(mdl, a + 16, i == 0 ? 11 : 31);
            int data = values + 20 * i;
            Ints(mdl, a + 56, data - a);
            mdl.AsSpan(1696, 20).CopyTo(mdl.AsSpan(data));
            // valid 2, total 11 or 31, holding the second sample for the tail.
            mdl[data + 11] = (byte)(i == 0 ? 11 : 31);
            Shorts(mdl, data + 14, (short)(i == 0 ? 6 : 14));
        }
        Ints(mdl, 752 + 56, 2, indices - 752, 0, 2, 1, 0, -1);
        Float(mdl, 752 + 84, -15, 0, 15, 0);
        Shorts(mdl, indices, 0, 1);
        using var scene = SourceEntry.Load(ModelSet.Source(mdl));
        var sequence = Assert.Single(scene.Describe(scene.Initial).Sequences);
        Assert.Equal(20, sequence.MaxFrame);
        Assert.Equal(25, sequence.Fps);
        Assert.Equal(2d / 3, sequence.Duration, 6);
        var frame = scene.Evaluate(scene.Initial with { Frame = 1 }, default);
        // 0.5 of the shorter animation gives X=2, 1.5 of the longer gives X=5.
        Assert.Equal(3.5f, frame.Pose.Bones[0].ToModel.M41, 5);
    }

    [Fact]
    public void MissingPoseEffectsAreReportedOnlyForTheAffectedFrame()
    {
        var mdl = ModelFixtures.Source();
        Ints(mdl, 752 + 12, 0x4000);
        using var scene = SourceEntry.Load(ModelSet.Source(mdl));
        Assert.True(scene.Describe(scene.Initial).Features["worldSpaceBlend"].Status.Available);
        var frame = scene.Evaluate(scene.Initial, default);
        Assert.DoesNotContain(frame.Pose.Warnings, w => w.Code == "pose_incomplete");
        Assert.DoesNotContain(scene.Info.Warnings, w => w.Code == "pose_incomplete");
        // SDK WorldSpaceSlerp retains the root translation, cancelling the inverse bind.
        Assert.Contains(SourceEntry.Corners(frame), v => v.Position == new Vector3(0, 2, 0));
    }

    [Fact]
    public void FullFramePositionAndConstantPackedOrientationAreCombined()
    {
        var mdl = ModelFixtures.Source(49);
        Ints(mdl, 640 + 12, 0x40); // STUDIO_FRAMEANIM
        Array.Clear(mdl, 1696, 80);
        Ints(mdl, 1696, 28, 36, 12);
        mdl[1696 + 24] = 0x12; // full-precision position and constant Quaternion48
        Shorts(mdl, 1696 + 28, short.MinValue, short.MinValue, 0x6000);
        Float(mdl, 1696 + 36, 2, 4, 6, 4, 8, 12);
        using var scene = SourceEntry.Load(ModelSet.Source(mdl));
        var pose = scene.Evaluate(scene.Initial with { Frame = .25 }, default).Pose;
        Assert.Equal(new Vector3(2.5f, 5, 7.5f), pose.Bones[0].ToModel.Translation);
        Assert.Equal(.5f, pose.Bones[0].ToModel.M11, 5);
        Assert.Equal(MathF.Sqrt(.75f), pose.Bones[0].ToModel.M12, 5);
    }

    [Theory]
    [InlineData(false, "unsupported_feature", "model_missing", null)]
    [InlineData(true, "missing_dependency", "missing_dependency", ModelSet.Ani)]
    public void DirectFrameRequestWithoutTimelineReportsTheSameReasonAsStepping(bool external,
        string code, string reason, string? path)
    {
        var mdl = ModelFixtures.Source(external: external);
        if (!external) Ints(mdl, 180, 0, 0, 0, 0);
        using var scene = SourceEntry.Load(ModelSet.Source(mdl));
        var error = Assert.Throws<ViewerException>(() =>
            scene.Evaluate(scene.Initial with { Frame = 0 }, default)).Error;
        Assert.Equal((code, 1, "frame", reason, path), (error.Code, error.ExitCode, error.Field, error.Reason, error.Path));
        Assert.Null(scene.Evaluate(scene.Initial, default).State.Frame);
    }

    [Fact]
    public async Task NoLocalTimelineAndMissingIncludeExplainUnavailableStepping()
    {
        var mdl = ModelFixtures.Source(include: true);
        Ints(mdl, 180, 0, 0, 0, 0);
        using var files = ModelSet.Source(mdl);
        await using var cli = new SourceCli();
        (await cli.Open(files)).Json();
        var error = (await cli.Request("step")).Error(1, "missing_dependency");
        Assert.Equal("models/demo/actions.mdl", error.GetProperty("path").GetString());
    }

    [Fact]
    [Trait("Category", "PwmvWarp")]
    public void MixedPanelsReachForcedWarpThroughProductionCommandsAndLooseMounts()
    {
        using var content = new ResourceFixture();
        using var files = Create();
        foreach (var file in files.Files.Values)
        {
            using var input = file.Open(default);
            using var copy = new MemoryStream();
            input.CopyTo(copy);
            content.Put("install/hl2/" + file.VirtualPath, copy.ToArray());
        }
        content.GameInfo("game |gameinfo_path|.");
        var services = new ViewerServices(new SceneLoader(content.Resolver(), [SourceEntry.Adapter()]),
            () => new SceneRenderer(true));
        using var viewer = new Viewer("mixed");
        string path = content.At("mixed.png");
        void Run(params string[] args)
        {
            var command = Arguments.Parse([.. args, "--json", "-o", path], default);
            var result = viewer.Execute(command, () => services, default);
            Assert.True(result.ExitCode == 0, result.Data.ToString());
        }
        Run("open", "-i", "game:" + ModelSet.Mug, "-p", "demo");
        Run("set", "-s", "mixed", "--view", "front", "--distance", "6", "--target", "0,0,0",
            "--fov", "90", "--background", "#133159");
        Run("shot", "-s", "mixed", "--size", "240x120");
        SourceRenderTests.CheckPanels(PreviewPng.Read(path, 240, 120));
    }

    [Fact]
    public async Task TextureInspectionUsesOriginalVtfMetadataAndOmitsFallbackPlaceholders()
    {
        using var files = Create();
        files.Add("materials/lab/chart.vtf", Materials.Vtf.Image(new byte[84], width: 4, height: 4, mips: 3));
        await using var cli = new SourceCli();
        (await cli.Open(files)).Json();
        var result = await cli.Ok("inspect", "textures");
        var rows = result.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(2, rows.Length);
        var standard = Assert.Single(rows, r => r.GetProperty("index").GetInt32() == 0);
        Assert.EndsWith("lab/chart.vtf", standard.GetProperty("path").GetString());
        Assert.Equal(4, standard.GetProperty("width").GetInt32());
        Assert.Equal(4, standard.GetProperty("height").GetInt32());
        Assert.Equal(1, standard.GetProperty("frames").GetInt32());
        Assert.Equal(3, standard.GetProperty("levels").GetInt32());
        Assert.True(standard.GetProperty("srgb").GetBoolean());
        Assert.False(standard.GetProperty("isCube").GetBoolean());
        var custom = Assert.Single(rows, r => r.GetProperty("index").GetInt32() == 1);
        Assert.Equal(0x2000, custom.GetProperty("flags").GetInt32());
        var dependencies = (await cli.Ok("state")).GetProperty("dependencies").EnumerateArray();
        Assert.Contains(dependencies, d => d.GetProperty("path").GetString() == "materials/lab/chart.vtf" &&
            d.TryGetProperty("origin", out _));
    }
}

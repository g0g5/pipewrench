using System.Numerics;
using Pipewrench.Tests.Models;
using Pipewrench.Tests.Pwmv.A;
using Pipewrench.Tests.Pwmv.D;
using Pwmv.Core.Contracts;
using Pwmv.Core.Models;
using Pwmv.Core.Rendering;
using Pwmv.Core.Source;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.F;

public sealed class SourceFrameTests
{
    [Theory]
    [InlineData(44, "sdk2013sp")]
    [InlineData(48, "sdk2013mp")]
    [InlineData(49, "sdk2013mp")]
    public void SourceEnablesIntegerPixelCentersForEveryEvaluatedFrame(int version, string template)
    {
        var files = Panels.Create(version, template);
        var loader = new SceneLoader(files, [new SourceAdapter()]);
        using var scene = loader.Load(new("game:" + ModelSet.Mug, "lab"), default);
        var initial = scene.Evaluate(scene.Initial, default);
        var other = scene.Evaluate(scene.Initial with
        {
            Frame = .5, Lod = 1, Skin = 1, Mode = "wireframe", Overlay = ["bones", "attachments", "hitboxes"]
        }, default);
        // The F tests must also run against the pre-projection contract.
        var property = typeof(SceneFrame).GetProperty("IntegerPixelCenters");
        Assert.NotNull(property);
        Assert.True(Assert.IsType<bool>(property.GetValue(initial)));
        Assert.True(Assert.IsType<bool>(property.GetValue(other)));
        var ordinary = new SceneFrame(initial.State, initial.Pose, initial.Meshes, initial.Warnings);
        Assert.False(Assert.IsType<bool>(property.GetValue(ordinary)));
    }

    [Theory, Trait("Category", "PwmvWarp")]
    [InlineData(.25f, 106, 31)]
    [InlineData(-.25f, 105, 30)]
    public void SourcePanelCoversIntegerSamplesAtFractionalScreenEdges(float shift, int left, int top)
    {
        using var scene = SourceEntry.Load(Panels.Create());
        using var renderer = new SceneRenderer(useWarp: true);
        var frame = scene.Evaluate(scene.Initial with { Bodygroups = new Dictionary<int, int> { [0] = 1 } }, default);
        // One 1.5 x 3 panel, centred at the origin. At 20 pixels/unit its
        // projected top left is (105 + shift, 30 + shift). Sampling at
        // integer coordinates detects both omitted and doubled offsets.
        var camera = new Camera(new Vector3(0, -shift / 20, shift / 20), 6, 0, 0, 0, 90);
        var image = renderer.Draw(new(frame, camera, Background, new(240, 120)));
        for (int y = 0; y < 120; y++)
        for (int x = 0; x < 240; x++)
        {
            bool covered = x >= left && x < left + 30 && y >= top && y < top + 60;
            if (covered != (image.Rgb(x, y) != Background))
                Assert.Fail($"Unexpected Source coverage at ({x}, {y}) for shift {shift}.");
        }
    }

    [Fact]
    public async Task ProductionCliUsesIntegerCentersAtBothAnimationDepths()
    {
        using var files = Panels.Create();
        await using var cli = new SourceCli();
        (await cli.Open(files)).Json();
        await cli.Ok("set", "--view", "front", "--distance", "6", "--fov", "90", "--target", "0,-0.0125,0.0125",
            "--bodygroup", "part=1", "--background", "#133159");
        var sheet = await cli.Ok("sheet", "--frames", "0,1", "--columns", "2", "--size", "240x120");
        var image = PreviewPng.Read(sheet.Image(480, 120), 480, 120);
        // Depths 6 and 5 put the two top left corners at (105.25, 30.25)
        // and (102.30, 24.30) within their respective cells.
        foreach (var (left, top) in new[] { (106, 31), (240 + 103, 25) })
        {
            image.Expect(left - 1, 60, Background);
            image.Expect(left + 8, top - 1, Background);
            Assert.NotEqual(Background, image.Rgb(left, 60));
            Assert.NotEqual(Background, image.Rgb(left + 8, top));
        }
    }

    [Fact]
    public async Task ProductionCliClassifiesDisplayAndLodFailuresWithoutCommitting()
    {
        using var files = ModelSet.Source();
        await using var cli = new SourceCli();
        (await cli.Open(files)).Json();
        foreach (var (field, input) in new[]
        {
            ("mode", "nonexistent"), ("overlay", "unavailable"), ("overlay", "bones,bones"),
            ("overlay", "bones,none"), ("lod", "57")
        })
        {
            var error = (await cli.Request("set", "--" + field, input)).Error(2, "invalid_argument");
            Assert.Equal(field, error.GetProperty("field").GetString());
        }
        foreach (var (field, option, reason) in new[]
        {
            ("mode", "smooth", "backend_unsupported"), ("overlay", "tangents", "backend_unsupported"),
            ("overlay", "attachments", "model_missing"), ("overlay", "hitboxes", "model_missing")
        })
        {
            var input = field == "mode" ? option : "bones," + option;
            var error = (await cli.Request("set", "--" + field, input)).Error(1, "unsupported_feature");
            Assert.Equal($"{field} {option}", error.GetProperty("field").GetString());
            Assert.Equal(reason, error.GetProperty("reason").GetString());
        }
        Assert.Equal(1, (await cli.Ok("state")).Revision());
    }

    [Theory]
    [InlineData("mode", "nonexistent")]
    [InlineData("overlay", "unavailable")]
    [InlineData("overlay", "bones,bones")]
    [InlineData("overlay", "bones,none")]
    public void EvaluateRejectsInvalidDisplayArguments(string field, string input)
    {
        using var scene = SourceEntry.Load(Panels.Create());
        var candidate = field == "mode" ? scene.Initial with { Mode = input }
            : scene.Initial with { Overlay = input.Split(',') };
        var error = Assert.Throws<ViewerException>(() => scene.Evaluate(candidate, default)).Error;
        Assert.Equal(("invalid_argument", 2, field), (error.Code, error.ExitCode, error.Field));
    }

    [Theory]
    [InlineData("mode", "smooth", "backend_unsupported")]
    [InlineData("overlay", "tangents", "backend_unsupported")]
    [InlineData("overlay", "attachments", "model_missing")]
    [InlineData("overlay", "hitboxes", "model_missing")]
    public void EvaluateDistinguishesModelDataFromBackendSupport(string field, string option, string reason)
    {
        using var scene = SourceEntry.Load(ModelSet.Source());
        Assert.DoesNotContain(option, scene.Describe(scene.Initial).Features[field].Values!);
        var candidate = field == "mode" ? scene.Initial with { Mode = option }
            : scene.Initial with { Overlay = ["bones", option] };
        var error = Assert.Throws<ViewerException>(() => scene.Evaluate(candidate, default)).Error;
        Assert.Equal(("unsupported_feature", 1, reason), (error.Code, error.ExitCode, error.Reason));
        Assert.Equal($"{field} {option}", error.Field);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(-1)]
    [InlineData(2)]
    [InlineData(57)]
    public void EvaluateReportsValidLodRange(int? lod)
    {
        using var scene = SourceEntry.Load(Panels.Create());
        var error = Assert.Throws<ViewerException>(() => scene.Evaluate(scene.Initial with { Lod = lod }, default)).Error;
        Assert.Equal(("invalid_argument", 2, "lod"), (error.Code, error.ExitCode, error.Field));
        Assert.Equal(0, error.Min);
        Assert.Equal(1, error.Max);
    }

    [Fact]
    public void EvaluateDistinguishesEmptyLodFromUnknownIndex()
    {
        var files = ModelSet.Source();
        var vtx = StudioFile.Vtx();
        D.Models.Ints(vtx, 186, 0, 0); // LOD 1 retains its mesh but has no strip groups.
        files.Add(ModelSet.Vtx, vtx);
        using var scene = SourceEntry.Load(files);
        var second = scene.Describe(scene.Initial).Lods[1];
        Assert.False(second.Status.Available);
        Assert.Equal("model_missing", second.Status.Reason);
        var error = Assert.Throws<ViewerException>(() => scene.Evaluate(scene.Initial with { Lod = 1 }, default)).Error;
        Assert.Equal(("unsupported_feature", 1, "lod", "model_missing"),
            (error.Code, error.ExitCode, error.Field, error.Reason));
        Assert.NotEmpty(scene.Evaluate(scene.Initial, default).Meshes);
    }
}

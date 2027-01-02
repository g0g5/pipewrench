using System.Text.Json;
using Pwmv.Core;
using Pwmv.Core.Contracts;
using Pwmv.Tests.Cli;

namespace Pwmv.Tests.Viewing;

public sealed class ModelViewerTests
{
    private static ModelViewer Open(Sandbox box)
    {
        var result = ModelViewer.Open(new OpenRequest(box.Model),
            () => new(new MeshLoader(box.Root), () => new RecordingRenderer(box.Root)), default);
        Assert.True(result.Succeeded, result.Error?.Message);
        Assert.Equal(Environment.ProcessId, int.Parse(File.ReadAllText(box.Worker)));
        return result.Value;
    }

    [Fact]
    public void OpenAndSetDoNotWriteImagesAndOnlyExplicitRendersDraw()
    {
        using var box = new Sandbox();
        using var viewer = Open(box);
        var initial = viewer.State;
        Assert.Equal(1, initial.Revision);
        var groups = new Dictionary<int, int> { [1] = 1 };
        var pose = new ViewerPose(Sequence: 3, Frame: 1.5, Skin: 1, Bodygroups: groups);
        var camera = initial.Camera with { Yaw = 35, Pitch = -10, Roll = 5, Distance = 15, Fov = 70 };
        var update = viewer.Set(pose, camera);
        Assert.True(update.Succeeded, update.Error?.Message);
        Assert.Same(update.Value, viewer.State);
        groups[1] = 0;
        Assert.Equal(1, viewer.State.Pose.Bodygroups![1]);
        Assert.Equal(0, initial.Pose.Bodygroups![1]);
        Assert.Equal(camera, viewer.State.Camera);
        Assert.Equal(2, viewer.State.Revision);
        Assert.False(File.Exists(box.InRoot("renders")));
        Assert.Empty(Directory.GetFiles(box.Root, "*.png", SearchOption.AllDirectories));

        string output = box.InRoot("render.png");
        Assert.True(viewer.RenderPng(output).Succeeded);
        Assert.Same(update.Value, viewer.State);
        var trace = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(output));
        Assert.Equal(35, trace.GetProperty("Yaw").GetDouble());
        Assert.Equal(1.5, trace.GetProperty("Frame").GetDouble());
        Assert.Equal(1, trace.GetProperty("Bodygroups").GetProperty("1").GetInt32());
        Assert.Equal(1, trace.GetProperty("Skin").GetInt32());
        var next = viewer.RenderPng(output, pose: new(Sequence: 1, Frame: 4));
        Assert.True(next.Succeeded);
        Assert.Equal(3, next.Value.Revision);
        Assert.Contains(next.Value.Warnings, w => w.Code == "pose_incomplete");
        Assert.DoesNotContain(update.Value.Warnings, w => w.Code == "pose_incomplete");
        Assert.Equal(0, viewer.Set(new(Sequence: 2)).Value!.Pose.Frame);
    }

    [Fact]
    public void SetRejectsUnrenderableProjectionWithoutDrawingOrCommitting()
    {
        using var box = new Sandbox();
        using var viewer = Open(box);
        var before = viewer.State;
        var result = viewer.Set(new(Frame: 2), before.Camera with { Fov = 1e-50 });

        Assert.False(result.Succeeded);
        Assert.Equal("render_failed", result.Error.Code);
        Assert.Equal("render", result.Error.Stage);
        Assert.Same(before, viewer.State);
        Assert.False(File.Exists(box.InRoot("renders")));

        string output = box.InRoot("after.png");
        Assert.True(viewer.RenderPng(output).Succeeded);
        var trace = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(output));
        Assert.Equal(before.Camera.Fov, trace.GetProperty("Fov").GetDouble());
        Assert.Equal(before.Pose.Frame, trace.GetProperty("Frame").GetDouble());
    }

    [Fact]
    public void ValidationAndCancellationReturnStructuredErrorsWithoutAdvancingState()
    {
        using var box = new Sandbox();
        using var viewer = Open(box);
        var before = viewer.State;
        var range = viewer.Set(new(Frame: 5));
        Assert.False(range.Succeeded);
        Assert.Null(range.Value);
        Assert.Equal("frame_out_of_range", range.Error.Code);
        Assert.Equal("validate", range.Error.Stage);
        Assert.Equal("frame", range.Error.Field);
        Assert.Equal(4, range.Error.Max);
        Assert.Equal("demo01.mdl", viewer.Set(new(Sequence: 0)).Error!.Path);
        Assert.Equal("frame", viewer.Set(new(Frame: double.NaN)).Error!.Field);
        Assert.Equal("pitch", viewer.Set(camera: before.Camera with { Pitch = double.PositiveInfinity }).Error!.Field);
        Assert.Equal("distance", viewer.Set(camera: before.Camera with { Distance = 0 }).Error!.Field);
        Assert.Equal("target", viewer.Set(camera: before.Camera with { Target = new(float.NaN) }).Error!.Field);
        Assert.Equal("output", viewer.RenderPng(box.InRoot("bad.mdl")).Error!.Field);
        Assert.Equal("width", viewer.RenderPng(box.InRoot("bad.png"), 0).Error!.Field);
        Assert.Equal("cancelled", viewer.Set(new(Frame: 2), cancellationToken: new(true)).Error!.Code);
        Assert.Same(before, viewer.State);
        Assert.False(File.Exists(box.InRoot("renders")));
    }

    [Theory]
    [InlineData("fail-render-1", "render_failed", "render")]
    [InlineData("fail-encode", "output_failed", "encode")]
    [InlineData("locked", "output_failed", "publish")]
    [InlineData("hold-encode", "cancelled", "output")]
    public async Task FailedRenderDiscardsTheCandidateAndKeepsThePreviousPng(string fault, string code, string stage)
    {
        using var box = new Sandbox();
        using var viewer = Open(box);
        var before = viewer.State;
        var path = Path.Combine(box.DirectoryAt("out"), "previous.png");
        File.WriteAllText(path, "previous");
        box.Touch(fault);
        using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using (var locked = fault == "locked" ? File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read) : null)
        {
            var task = Task.Run(() => viewer.RenderPng(path, 64, 64, new(Frame: 2), before.Camera with { Yaw = 18 }, cancel.Token));
            if (fault == "hold-encode")
            {
                await box.WaitFor("entered-encode");
                cancel.Cancel();
            }
            var result = await task;
            Assert.False(result.Succeeded);
            Assert.Equal(code, result.Error.Code);
            Assert.Equal(stage, result.Error.Stage);
        }
        Assert.Same(before, viewer.State);
        Assert.Equal("previous", File.ReadAllText(path));
        Assert.Equal(path, Assert.Single(Directory.GetFileSystemEntries(box.InRoot("out"))));
        File.Delete(box.InRoot(fault));
        Assert.True(viewer.RenderPng(path, 64, 64).Succeeded);
        var trace = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(path));
        Assert.Equal(before.Pose.Frame, trace.GetProperty("Frame").GetDouble());
        Assert.Equal(before.Camera.Yaw, trace.GetProperty("Yaw").GetDouble());
    }

    [Fact]
    public void CancelledOpenReleasesBothSceneAndRenderer()
    {
        using var box = new Sandbox();
        using var cancellation = new CancellationTokenSource();
        var result = ModelViewer.Open(new OpenRequest(box.Model), () => new(new MeshLoader(box.Root), () =>
        {
            var renderer = new RecordingRenderer(box.Root);
            cancellation.Cancel();
            return renderer;
        }), cancellation.Token);
        Assert.False(result.Succeeded);
        Assert.Equal("cancelled", result.Error.Code);
        Assert.True(File.Exists(box.InRoot("renderer-disposed")));
        Assert.True(File.Exists(box.InRoot("scene-disposed")));
    }

    [Fact]
    public void OpenFailureDisposesAcquiredResourcesAndDisposeIsIdempotent()
    {
        using var box = new Sandbox();
        var missing = ModelViewer.Open(box.Model);
        Assert.Equal("model_not_found", missing.Error!.Code);
        Assert.Equal(box.Model, missing.Error.Path);
        Assert.Equal("profile_required", ModelViewer.Open("game:models/test.mdl").Error!.Code);
        Assert.Equal("cancelled", ModelViewer.Open(box.Model, cancellationToken: new(true)).Error!.Code);
        var failure = ModelViewer.Open(new OpenRequest(box.Model),
            () => new(new MeshLoader(box.Root), () => throw new InvalidOperationException("No device")), default);
        Assert.Equal("backend_unavailable", failure.Error!.Code);
        Assert.True(File.Exists(box.InRoot("scene-disposed")));
        File.Delete(box.InRoot("scene-disposed"));

        var viewer = Open(box);
        viewer.Dispose();
        viewer.Dispose();
        Assert.True(File.Exists(box.InRoot("renderer-disposed")));
        Assert.True(File.Exists(box.InRoot("scene-disposed")));
        Assert.Equal("viewer_closed", viewer.Set(new(Frame: 1)).Error!.Code);
        Assert.Equal("viewer_closed", viewer.RenderPng(box.InRoot("closed.png")).Error!.Code);
    }
}

using System.Text.Json;
using Pwmv.Tests.Cli;

namespace Pwmv.Tests.Session;

public sealed class TransactionTests
{
    private static string ExistingTarget(Sandbox box)
    {
        string path = Path.Combine(box.DirectoryAt("结果"), "previous.png");
        File.WriteAllText(path, "previous contents");
        return path;
    }

    private static void Unchanged(string path)
    {
        Assert.Equal("previous contents", File.ReadAllText(path));
        Assert.Equal(path, Assert.Single(Directory.GetFileSystemEntries(Path.GetDirectoryName(path)!)));
    }

    internal static async Task<double> BoneY(Sandbox box)
    {
        var result = await box.Ok("inspect", "bones");
        return Assert.Single(result.GetProperty("items").EnumerateArray()).GetProperty("translationY").GetDouble();
    }

    [Theory]
    [InlineData("missing-model", "model_not_found")]
    [InlineData("fail-render-1", "render_failed")]
    [InlineData("fail-encode", "output_failed")]
    [InlineData("locked", "output_failed")]
    [InlineData("cancel", "cancelled")]
    public async Task UnpublishedOpenDoesNotLeakASessionOrReplaceTheFile(string fault, string code)
    {
        using var box = new Sandbox();
        string path = ExistingTarget(box);
        box.Touch(fault == "cancel" ? "hold-render" : fault);
        using var locked = fault == "locked" ? File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read) : null;
        var pending = box.Host(["open", "-i", box.Model, "-o", path], cancel: box.InRoot("abort"));
        if (fault == "cancel")
        {
            await box.WaitFor("entered-render", pending);
            box.Touch("abort");
        }
        var error = (await pending.WaitAsync(TimeSpan.FromSeconds(10))).Error(fault == "cancel" ? 130 : 1, code);
        if (fault == "missing-model") Assert.Equal(box.Model, error.GetProperty("path").GetString());
        else
        {
            await box.WaitFor("scene-disposed");
            await box.WaitFor("renderer-disposed");
        }
        Unchanged(path);
        Assert.Empty((await box.Cli("list", "--json")).Json().EnumerateArray());
    }

    [Theory]
    [InlineData("validation", "frame_out_of_range")]
    [InlineData("fail-render-2", "render_failed")]
    [InlineData("fail-encode", "output_failed")]
    [InlineData("locked", "output_failed")]
    public async Task FailureRetainsFileSettingsRevisionAndCommittedPose(string fault, string code)
    {
        using var box = new Sandbox();
        await box.Open();
        var before = await box.State(1);
        double bone = await BoneY(box);
        string path = ExistingTarget(box);
        box.Touch(fault);
        using (var locked = fault == "locked" ? File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read) : null)
        {
            var result = await box.Request("set", "--skin", "green", "--frame", fault == "validation" ? "5" : "2", "-o", path);
            var error = result.Error(fault == "validation" ? 2 : 1, code);
            Assert.Equal(1, error.Revision());
            Assert.Equal(box.Id, error.GetProperty("session").GetString());
        }
        Unchanged(path);
        Assert.True(JsonElement.DeepEquals(before, await box.State(1)));
        Assert.Equal(bone, await BoneY(box));
        File.Delete(box.InRoot(fault));
        var step = await box.Ok("step", "-o", path, "--if-revision", "1");
        Assert.Equal(2, step.Revision());
        Assert.Equal(path, step.Image());
        Assert.NotEqual("previous contents", File.ReadAllText(path));
        Assert.NotEqual(bone, await BoneY(box));
        await box.Ok("close");
    }

    [Theory]
    [InlineData("render", false)]
    [InlineData("encode", false)]
    [InlineData("encode", true)]
    public async Task CancelInFlightBeforePublishingDiscardsCandidateAndTemporaryFile(string stage, bool sheet)
    {
        using var box = new Sandbox();
        await box.Open();
        await box.Ok("set", "--frame", "1.5");
        var before = await box.State(2);
        double bone = await BoneY(box);
        string path = ExistingTarget(box);
        box.Touch("hold-" + stage);
        string[] args = sheet ? ["sheet", "--frames", "0,2,4"] : ["step"];
        var pending = box.Host([.. args, "-s", box.Id, "-o", path], cancel: box.InRoot("abort"));
        await box.WaitFor("entered-" + stage, pending);
        Assert.Equal("previous contents", File.ReadAllText(path));
        if (stage == "encode") Assert.Equal(2, Directory.GetFiles(Path.GetDirectoryName(path)!).Length);
        box.Touch("abort");
        var error = (await pending.WaitAsync(TimeSpan.FromSeconds(5))).Error(130, "cancelled");
        Assert.Equal(2, error.Revision());
        File.Delete(box.InRoot("hold-" + stage));
        Unchanged(path);
        Assert.True(JsonElement.DeepEquals(before, await box.State(2)));
        Assert.Equal(bone, await BoneY(box));
        Assert.Equal(3, (await box.Ok("step")).Revision());
        await box.Ok("close");
    }

    [Fact]
    public async Task CancelQueuedStepWhileAnotherClientIsStillRendering()
    {
        using var box = new Sandbox();
        await box.Open();
        box.Touch("hold-render");
        var first = box.Request("step");
        await box.WaitFor("entered-render", first);
        var queued = box.Host(["step", "-s", box.Id, "-o", "cancelled.png"], cancel: box.InRoot("abort"));
        await Task.Delay(500);
        Assert.False(queued.IsCompleted);
        box.Touch("abort");
        (await queued.WaitAsync(TimeSpan.FromSeconds(5))).Error(130, "cancelled");
        Assert.False(first.IsCompleted);
        File.Delete(box.InRoot("hold-render"));
        Assert.Equal(2, (await first).Json().Revision());
        Assert.Equal(1, (await box.State(2)).GetProperty("frame").GetDouble());
        Assert.False(File.Exists(box.InRoot("cancelled.png")));
        Assert.Equal(2, File.ReadAllLines(box.InRoot("renders")).Length);
        await box.Ok("close");
    }

    [Fact]
    public async Task LostClientResponseLeavesOneRecoverableConsistentOutcome()
    {
        using var box = new Sandbox();
        await box.Open();
        string path = ExistingTarget(box);
        box.Touch("hold-render");
        var step = box.Host(["step", "-s", box.Id, "-o", path], cancel: box.InRoot("client"));
        await box.WaitFor("entered-render", step);
        box.Touch("client.disconnect");
        Assert.Equal(98, (await step.WaitAsync(TimeSpan.FromSeconds(5))).ExitCode);
        File.Delete(box.InRoot("hold-render"));

        // No cancellation acknowledgement was received. Reconcile from state before
        // retrying anything: either the old snapshot or one complete step is legitimate.
        var state = await box.Ok("state");
        int revision = state.Revision();
        Assert.InRange(revision, 1, 2);
        Assert.Equal(revision - 1, state.GetProperty("settings").GetProperty("frame").GetDouble());
        if (revision == 1) Unchanged(path);
        else
        {
            var trace = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(path));
            Assert.Equal(1, trace.GetProperty("Frame").GetDouble());
        }
        await box.Ok("close");
    }

    [Fact]
    public async Task CancellationAfterCloseStartsDisposalCannotUndoTheCommit()
    {
        using var box = new Sandbox();
        await box.Open();
        box.Touch("hold-dispose");
        var closing = box.Host(["close", "-s", box.Id], cancel: box.InRoot("abort"));
        await box.WaitFor("entered-dispose", closing);
        box.Touch("abort");
        await Task.Delay(250);
        File.Delete(box.InRoot("hold-dispose"));
        Assert.True((await closing).Json().GetProperty("closed").GetBoolean());
        (await box.Request("state")).Error(1, "session_not_found");
    }

    [Fact]
    public async Task FailureAfterFirstSheetCellRestoresPoseAndDoesNotPublish()
    {
        using var box = new Sandbox();
        await box.Open();
        await box.Ok("set", "--frame", "2.5");
        double bone = await BoneY(box);
        var before = await box.State(2);
        string path = ExistingTarget(box);
        box.Touch("fail-render-4");
        (await box.Request("sheet", "--frames", "0,1,3", "-o", path)).Error(1, "render_failed");
        Unchanged(path);
        Assert.True(JsonElement.DeepEquals(before, await box.State(2)));
        Assert.Equal(bone, await BoneY(box));
        await box.Ok("close");
    }
}

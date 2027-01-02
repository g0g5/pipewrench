using System.Diagnostics;
using System.Text.Json;
using Pwmv.Core.Contracts;
using Pwmv.Tests.Cli;

namespace Pwmv.Tests.Session;

public sealed class SessionTests
{
    [Fact]
    public async Task RedirectsReachEofWhileWorkerLivesAndPathsBelongToEachCallingDirectory()
    {
        using var box = new Sandbox();
        string game = box.DirectoryAt("My 游戏");
        var opened = await box.Open(null, "--game-dir", @".\My 游戏", "--profile", "local");
        var request = JsonSerializer.Deserialize<OpenRequest>(File.ReadAllText(box.InRoot("request")))!;
        Assert.Equal(box.Model, request.Input);
        Assert.Equal(game, request.GameDir);
        Assert.Equal("local", request.Profile);
        Assert.Equal("goldsrc", opened.GetProperty("engine").GetString());
        Assert.Equal("goldsrc-managed", opened.GetProperty("backend").GetString());
        Assert.Equal("hl25", opened.GetProperty("baseline").GetString());
        string initial = opened.Image();
        Assert.Equal(Path.Combine(box.Root, "pwmv", box.Id), Path.GetDirectoryName(initial), ignoreCase: true);
        string other = box.DirectoryAt("another 目录");
        var shot = (await box.Host(["shot", "--session", box.Id, "--output", @".\子目录\帧 1.png"], cwd: other)).Json();
        Assert.Equal(Path.Combine(other, "子目录", "帧 1.png"), shot.Image());
        string second = (await box.Ok("shot")).Image();
        Assert.NotEqual(initial, second);
        var listed = Assert.Single((await box.Cli("list", "--json")).Json().EnumerateArray());
        Assert.Equal(box.Id, listed.GetProperty("session").GetString());
        Assert.Equal(1, listed.Revision());
        Assert.Equal("local", listed.GetProperty("profile").GetString());
        Assert.Equal("goldsrc-managed", listed.GetProperty("backend").GetString());
        Assert.False(string.IsNullOrEmpty(listed.GetProperty("model").GetString()));
        Assert.InRange((listed.GetProperty("idleDeadline").GetDateTimeOffset() - DateTimeOffset.UtcNow).TotalSeconds, 870, 901);
        (await box.Cli("state", "--json")).Error(2);
        var text = await box.Cli("shot", "-s", box.Id, "-o", "text.png");
        Assert.Equal(0, text.ExitCode);
        Assert.Contains(box.Id, text.Stdout);
        Assert.Contains(box.InRoot("text.png"), text.Stdout);
        var close = await box.Ok("close", "--if-revision", "1");
        Assert.True(close.GetProperty("closed").GetBoolean());
        Assert.Equal(1, close.Revision());
        await box.WaitFor("renderer-disposed");
        await box.WaitFor("scene-disposed");
        Assert.Empty((await box.Cli("list", "--json")).Json().EnumerateArray());
        foreach (var path in new[] { initial, second, shot.Image() }) Assert.True(File.Exists(path));
        (await box.Request("state")).Error(1, "session_not_found");
    }

    [Fact]
    public async Task VirtualPathIsNotExpandedAsAWindowsFileName()
    {
        using var box = new Sandbox();
        const string input = "game:models/兵 种.mdl";
        var opened = (await box.Host(["open", "--input", input, "-p", "custom"])).Json();
        var request = JsonSerializer.Deserialize<OpenRequest>(File.ReadAllText(box.InRoot("request")))!;
        Assert.Equal(input, request.Input);
        Assert.Equal(input, opened.GetProperty("model").GetString());
        Assert.Equal("custom", request.Profile);
        (await box.Cli("close", "-s", opened.GetProperty("session").GetString()!, "--json")).Json();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CrashedWorkerIsRemovedOnDiscovery(bool discoverByList)
    {
        using var box = new Sandbox();
        await box.Open();
        var previous = box.Id;
        int pid = int.Parse(File.ReadAllText(box.Worker));
        using var worker = Process.GetProcessById(pid);
        box.Touch("stop-" + pid);
        await worker.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(97, worker.ExitCode);
        if (discoverByList)
            Assert.Empty((await box.Cli("list", "--json")).Json().EnumerateArray());
        else
            (await box.Request("state")).Error(1, "session_lost");
        (await box.Request("state")).Error(1, "session_not_found");
        await box.Open();
        Assert.NotEqual(previous, box.Id);
        await box.Ok("close");
    }

    [Fact]
    public async Task ListPreservesLiveSessionWhenRegistrationIsTemporarilyUnreadable()
    {
        using var box = new Sandbox();
        await box.Open("", "--idle-timeout", "0");
        await box.Ok("step");
        var before = await box.State(2);
        using var worker = Process.GetProcessById(int.Parse(File.ReadAllText(box.Worker)));
        var path = Assert.Single(Directory.GetFiles(box.Root, box.Id + ".json", SearchOption.AllDirectories));

        // Deny reads but allow deletion. FileShare.None would mask an erroneous cleanup.
        using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Delete))
            (await box.Cli("list", "--json")).Json();

        bool retained = File.Exists(path);
        var state = await box.Cli("state", "-s", box.Id, "--json");
        Assert.False(worker.HasExited);
        Assert.True(retained, $"list removed a live worker's registration. After unlock: {state.Stdout}");
        var after = state.Json();
        Assert.Equal(box.Id, after.GetProperty("session").GetString());
        Assert.Equal(2, after.Revision());
        Assert.True(JsonElement.DeepEquals(before, after.GetProperty("settings")));
        await box.Ok("close");
    }

    [Fact]
    public async Task ListProbesTheEndpointEvenIfPidAndProcessStartTimeStillMatch()
    {
        using var box = new Sandbox();
        await box.Open();
        int pid = int.Parse(File.ReadAllText(box.Worker));
        using var worker = Process.GetProcessById(pid);
        string linger = "linger-" + pid;
        box.Touch(linger);
        // Replay only files from this isolated home. Do not rely on a registry filename
        // or schema. The same worker and PID stay alive after CommandHost returns.
        var files = Directory.EnumerateFiles(box.Root, "*", SearchOption.AllDirectories)
            .Where(p => !p.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            .ToDictionary(p => p, File.ReadAllBytes);
        var close = box.Request("close");
        try
        {
            await box.WaitFor("endpoint-ended");
            var removed = files.Where(kv => !File.Exists(kv.Key)).ToArray();
            Assert.NotEmpty(removed);
            foreach (var (path, data) in removed)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllBytes(path, data);
            }
            Assert.False(worker.HasExited);
            Assert.Empty((await box.Cli("list", "--json")).Json().EnumerateArray());
            Assert.False(worker.HasExited);
            (await box.Request("state")).Error(1, "session_not_found");
        }
        finally { File.Delete(box.InRoot(linger)); }
        (await close).Json();
    }

    [Fact]
    public async Task ListDoesNotRenewIdleDeadlineAndActiveWorkGetsANewDeadline()
    {
        using var box = new Sandbox();
        await box.Open("", "--idle-timeout", "2");
        box.Touch("hold-render");
        var step = box.Request("step");
        await box.WaitFor("entered-render", step);
        await Task.Delay(2200);
        File.Delete(box.InRoot("hold-render"));
        Assert.Equal(2, (await step).Json().Revision());
        var time = Stopwatch.StartNew();
        var deadlines = new List<DateTimeOffset>();
        while (time.Elapsed < TimeSpan.FromSeconds(7))
        {
            var list = (await box.Cli("list", "--json")).Json();
            if (list.GetArrayLength() == 0) break;
            deadlines.Add(Assert.Single(list.EnumerateArray()).GetProperty("idleDeadline").GetDateTimeOffset());
            await Task.Delay(250);
        }
        Assert.True(deadlines.Count >= 2);
        Assert.Single(deadlines.Distinct());
        Assert.InRange(time.Elapsed.TotalSeconds, 1, 6.99);
        (await box.Request("state")).Error(1, "session_not_found");
        await box.WaitFor("scene-disposed");
    }

    [Fact]
    public async Task CompetingClientsCheckRevisionInsideTheSerialQueue()
    {
        using var box = new Sandbox();
        await box.Open();
        box.Touch("hold-render");
        var first = box.Request("step", "--if-revision", "1");
        await box.WaitFor("entered-render", first);
        var second = box.Cli("step", "-s", box.Id, "--if-revision", "1", "-o", "loser.png", "--json");
        await Task.Delay(300);
        Assert.False(second.IsCompleted);
        File.Delete(box.InRoot("hold-render"));
        Assert.Equal(2, (await first).Json().Revision());
        var conflict = (await second).Error(1, "revision_conflict");
        Assert.Equal(2, conflict.Revision());
        Assert.Equal(box.Id, conflict.GetProperty("session").GetString());
        Assert.False(File.Exists(box.InRoot("loser.png")));
        foreach (var command in new[] { "state", "capabilities", "reset", "shot", "close" })
            (await box.Request(command, "--if-revision", "1")).Error(1, "revision_conflict");
        Assert.Equal(2, File.ReadAllLines(box.InRoot("renders")).Length);
        Assert.Equal(1, (await box.State(2)).GetProperty("frame").GetDouble());
        var requests = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => box.Request("step")));
        Assert.Equal(new[] { 3, 4, 5 }, requests.Select(r => r.Json().Revision()).Order());
        Assert.Equal(4, (await box.State(5)).GetProperty("frame").GetDouble());
        await box.Ok("close");
    }

    [Fact]
    public async Task CloseQueuesBehindEarlierWorkAndAnotherSessionRunsIndependently()
    {
        using var box = new Sandbox();
        await box.Open("", "--idle-timeout", "0");
        string first = box.Id;
        int pid = int.Parse(File.ReadAllText(box.Worker));
        await box.Open();
        Assert.NotEqual(pid, int.Parse(File.ReadAllText(box.Worker)));
        Assert.NotEqual(first, box.Id);
        box.Touch("hold-render");
        var step = box.Host(["step", "-s", first]);
        await box.WaitFor("entered-render", step);
        var close = box.Host(["close", "-s", first]);
        Assert.Equal(0, (await box.State(1).WaitAsync(TimeSpan.FromSeconds(5))).GetProperty("frame").GetDouble());
        Assert.False(close.IsCompleted);
        File.Delete(box.InRoot("hold-render"));
        Assert.Equal(2, (await step).Json().Revision());
        Assert.Equal(2, (await close).Json().Revision());
        await box.Ok("close");
    }
}

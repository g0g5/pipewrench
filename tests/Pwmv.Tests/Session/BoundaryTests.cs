using System.Buffers.Binary;
using System.IO.Pipes;
using System.Text.Json;
using System.Text.Json.Nodes;
using Pwmv.Tests.Cli;

namespace Pwmv.Tests.Session;

public sealed class BoundaryTests
{
    [Fact]
    public async Task PrivateRegistrationIsCheckedBeforeConnectingAndCannotBeAliased()
    {
        using var box = new Sandbox();
        await box.Open();
        var path = Assert.Single(Directory.GetFiles(box.Root, box.Id + ".json", SearchOption.AllDirectories));
        var entry = JsonNode.Parse(File.ReadAllText(path))!;
        Assert.Equal(int.Parse(File.ReadAllText(box.Worker)), entry["pid"]!.GetValue<int>());
        string alias = "mv_" + box.Id[3..].ToUpperInvariant();
        if (alias != box.Id)
            (await box.Cli("state", "-s", alias, "--json")).Error(1, "session_not_found");
        (await box.Cli("state", "-s", "../" + box.Id, "--json")).Error(1, "session_not_found");
        await box.State(1);
        await box.Ok("close");

        foreach (var invalid in new[] { "{", "null", new string(' ', 4097), entry.ToJsonString() })
        {
            File.WriteAllText(path, invalid);
            (await box.Request("state")).Error(1, "session_lost");
            Assert.False(File.Exists(path));
            (await box.Request("state")).Error(1, "session_not_found");
        }
    }

    [Fact]
    public async Task LockedRegistrationDoesNotHideOtherWorkersOrLoseTheTargetOfADirectCommand()
    {
        using var box = new Sandbox();
        await box.Open();
        var first = box.Id;
        var path = Assert.Single(Directory.GetFiles(box.Root, first + ".json", SearchOption.AllDirectories));
        await box.Open();
        using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Delete))
        {
            var failure = (await box.Cli("step", "-s", first, "--json")).Error(1, "session_unavailable");
            Assert.Equal("registration", failure.GetProperty("stage").GetString());
            var listed = Assert.Single((await box.Cli("list", "--json")).Json().EnumerateArray());
            Assert.Equal(box.Id, listed.GetProperty("session").GetString());
        }
        Assert.Equal(1, (await box.Cli("state", "-s", first, "--json")).Json().Revision());
        (await box.Cli("close", "-s", first, "--json")).Json();
        await box.Ok("close");
    }

    [Fact]
    public async Task BusyPipeTimeoutDoesNotRemoveAValidRegistration()
    {
        using var box = new Sandbox();
        var id = "mv_" + Guid.NewGuid().ToString("N");
        string name = "pwmv-" + id;
        using var server = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        using var client = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);
        var accept = server.WaitForConnectionAsync();
        await client.ConnectAsync(3000);
        await accept;
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        string path = Path.Combine(box.DirectoryAt("pwmv/sessions"), id + ".json");
        var entry = new { version = 1, session = id, pipe = name, pid = process.Id, startTime = process.StartTime.ToUniversalTime().Ticks };
        File.WriteAllText(path, JsonSerializer.Serialize(entry));
        (await box.Cli("state", "-s", id, "--json")).Error(1, "session_unavailable");
        Assert.True(File.Exists(path));
    }

    [Fact]
    public async Task ProbeDuringOpenAndRenderShowsOnlyCommittedSnapshots()
    {
        using var box = new Sandbox();
        box.Touch("hold-render");
        var open = box.Open("", "--idle-timeout", "0");
        await box.WaitFor("entered-render");
        Assert.Empty((await box.Cli("list", "--json")).Json().EnumerateArray());
        File.Delete(box.InRoot("hold-render"));
        await open;
        File.Delete(box.InRoot("entered-render"));

        box.Touch("hold-render");
        var step = box.Request("step");
        await box.WaitFor("entered-render", step);
        var listed = Assert.Single((await box.Cli("list", "--json").WaitAsync(TimeSpan.FromSeconds(5))).Json().EnumerateArray());
        Assert.Equal(1, listed.Revision());
        Assert.Equal("busy", listed.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, listed.GetProperty("idleDeadline").ValueKind);
        File.Delete(box.InRoot("hold-render"));
        Assert.Equal(2, (await step).Json().Revision());
        await box.Ok("close");
    }

    [Fact]
    public async Task IncompleteAndOversizedMessagesDoNotBlockTheQueue()
    {
        using var box = new Sandbox();
        await box.Open();
        var path = Assert.Single(Directory.GetFiles(box.Root, box.Id + ".json", SearchOption.AllDirectories));
        string name = JsonNode.Parse(File.ReadAllText(path))!["pipe"]!.GetValue<string>();
        using var incomplete = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);
        await incomplete.ConnectAsync(3000);
        await incomplete.WriteAsync(new byte[] { 10 });
        using var oversized = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);
        await oversized.ConnectAsync(3000);
        byte[] header = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(header, int.MaxValue);
        await oversized.WriteAsync(header);
        await box.State(1).WaitAsync(TimeSpan.FromSeconds(5));
        await box.Ok("close").WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task InvalidTypesAliasesAndOutputStreamsDoNotRender()
    {
        using var box = new Sandbox();
        await box.Open();
        foreach (var input in new[]
        {
            """{"yaw":"2"}""", """{"frame":null}""", """{"projection":1}""", """{"target":[1,2,"3"]}""",
            """{"bodygroups":{"hat":1,"0":0}}""", """{"bodygroups":[]}""", """{"overlay":"bones"}""",
            """{"overlay":["bones","bones"]}""", """{"fov":180}""", """{"distance":0}"""
        })
            (await box.Host(["set", "-s", box.Id, "--from-json"], input)).Error(2);
        foreach (string output in new[] { "model.mdl", "image.png:stream.png" })
            (await box.Request("shot", "-o", output)).Error(2);
        var result = (await box.Request("set", "--yaw", "2", "--yaw", "3")).Error(2);
        Assert.Equal(box.Id, result.GetProperty("session").GetString());
        Assert.Single(File.ReadAllLines(box.InRoot("renders")));
        await box.State(1);
        await box.Ok("close");
    }

    [Fact]
    public async Task UnsupportedValuesGiveTheSameReasonsAsCapabilities()
    {
        using var box = new Sandbox();
        await box.Open();
        var features = (await box.Ok("capabilities")).GetProperty("features");
        foreach (var (option, value) in new[] { ("overlay", "hitboxes"), ("mode", "smooth"), ("projection", "ortho") })
        {
            var status = features.GetProperty(option).GetProperty("unavailable").GetProperty(value);
            var error = (await box.Request("set", "--" + option, value)).Error(1, "unsupported_feature");
            Assert.Equal(status.GetProperty("reason").GetString(), error.GetProperty("reason").GetString());
            (await box.Request("set", "--" + option, "misspelled")).Error(2);
        }
        Assert.Single(File.ReadAllLines(box.InRoot("renders")));
        await box.Ok("close");
    }

    [Fact]
    public async Task PreviewWarningsAndNamedSkinCellsReflectOnlyTheRequestedSamples()
    {
        using var box = new Sandbox();
        await box.Open();
        var frames = await box.Ok("sheet", "--frames", "4,4,0");
        var warning = Assert.Single(frames.GetProperty("warnings").EnumerateArray(),
            w => w.GetProperty("code").GetString() == "pose_incomplete");
        Assert.Equal("Missing IK", warning.GetProperty("message").GetString());
        var skins = await box.Ok("sheet", "--skins", "green,red");
        Assert.Equal(new[] { 1, 0 }, skins.GetProperty("cells").EnumerateArray().Select(c => c.GetProperty("value").GetInt32()));
        Assert.DoesNotContain(skins.GetProperty("warnings").EnumerateArray(),
            w => w.GetProperty("code").GetString() == "pose_incomplete");
        Assert.Equal(0, (await box.State(1)).GetProperty("skin").GetInt32());
        await box.Ok("close");
    }
}

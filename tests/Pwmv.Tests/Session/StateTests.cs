using System.Text.Json;
using Pwmv.Tests.Cli;

namespace Pwmv.Tests.Session;

public sealed class StateTests
{
    private static async Task Replay(Sandbox box, int revision)
    {
        var settings = await box.State(revision);
        foreach (var excluded in new[] { "revision", "model", "profile", "warnings", "view", "session", "backend" })
            Assert.False(settings.TryGetProperty(excluded, out _), excluded);
        var replay = (await box.Host(["set", "--session", box.Id, "--if-revision", revision.ToString(), "--from-json"],
            settings.GetRawText())).Json();
        Assert.Equal(revision + 1, replay.Revision());
        replay.Image();
        Assert.True(JsonElement.DeepEquals(settings, await box.State(revision + 1)));
    }

    [Fact]
    public async Task SetMergesValuesAndResetRestoresTheInitialSnapshot()
    {
        using var box = new Sandbox();
        await box.Open();
        var initial = await box.State(1);
        Assert.Equal(1, initial.GetProperty("sequence").GetInt32());
        Assert.Equal(0, initial.GetProperty("frame").GetDouble());
        Assert.Equal("textured", initial.GetProperty("mode").GetString());
        Assert.Equal("#30343B", initial.GetProperty("background").GetString(), ignoreCase: true);
        Assert.Equal("perspective", initial.GetProperty("projection").GetString());
        Assert.Equal(60, initial.GetProperty("fov").GetDouble());
        Assert.Equal(-45, initial.GetProperty("yaw").GetDouble());
        Assert.Equal(35.264, initial.GetProperty("pitch").GetDouble(), 3);
        var result = await box.Ok("set", "--yaw", "-35.5", "--pitch", "12", "--roll", "-5", "--target", "-2,0,3",
            "--distance", "140", "--fov", "50", "--background", "#0AC401", "--bodygroup", "hat=cap",
            "--bodygroup", "1=1", "--skin", "green", "--overlay", "bones,attachments", "--frame", "1.25");
        var trace = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(result.Image()));
        Assert.Equal(0x0AC401u, trace.GetProperty("Background").GetUInt32());
        Assert.Equal(-35.5, trace.GetProperty("Yaw").GetDouble());
        Assert.Equal(50, trace.GetProperty("Fov").GetDouble());
        Assert.Equal(new[] { -2, 0, 3 }, trace.GetProperty("target").EnumerateArray().Select(v => v.GetInt32()));
        var state = await box.State(2);
        Assert.Equal(1.25, state.GetProperty("frame").GetDouble());
        Assert.Equal(1, state.GetProperty("skin").GetInt32());
        foreach (var id in new[] { "0", "1" }) Assert.Equal(1, state.GetProperty("bodygroups").GetProperty(id).GetInt32());
        Assert.Equal(new[] { "bones", "attachments" }, state.GetProperty("overlay").EnumerateArray().Select(v => v.GetString()));
        await Replay(box, 2);
        var patch = (await box.Host(["set", "-s", box.Id, "--from-json"],
            """{"view":"front","bodygroups":{"0":0},"overlay":["wireframe"]}""")).Json();
        Assert.Equal(4, patch.Revision());
        var merged = await box.State(4);
        Assert.Equal(0, merged.GetProperty("bodygroups").GetProperty("0").GetInt32());
        Assert.Equal(1, merged.GetProperty("bodygroups").GetProperty("1").GetInt32());
        Assert.Equal(140, merged.GetProperty("distance").GetDouble());
        Assert.Equal(1.25, merged.GetProperty("frame").GetDouble());
        Assert.Equal("wireframe", Assert.Single(merged.GetProperty("overlay").EnumerateArray()).GetString());
        await box.Ok("set", "--overlay", "none", "--mode", "wireframe");
        var wire = await box.State(5);
        Assert.Empty(wire.GetProperty("overlay").EnumerateArray());
        Assert.Equal("wireframe", wire.GetProperty("mode").GetString());
        (await box.Ok("reset")).Image();
        Assert.True(JsonElement.DeepEquals(initial, await box.State(6)));
        await box.Ok("close");
    }

    [Fact]
    public async Task PartialPreviewOmitsUnwritableSettingsAndReportsDependenciesConsistently()
    {
        using var box = new Sandbox();
        box.Touch("partial");
        var open = await box.Open();
        var state = await box.State(1);
        foreach (var key in new[] { "sequence", "frame", "skin", "lod" }) Assert.False(state.TryGetProperty(key, out _));
        Assert.Equal("untextured", state.GetProperty("mode").GetString());
        foreach (var response in new[] { open, await box.Ok("state"), await box.Ok("shot") })
        {
            var warnings = response.GetProperty("warnings").EnumerateArray().ToArray();
            Assert.Contains(warnings, w => w.GetProperty("code").GetString() == "missing_dependency" &&
                w.GetProperty("path").GetString() == "demoT.mdl" && !string.IsNullOrEmpty(w.GetProperty("message").GetString()));
        }
        var features = (await box.Ok("capabilities")).GetProperty("features");
        Assert.False(features.GetProperty("skin").GetProperty("available").GetBoolean());
        Assert.Equal("missing_dependency", features.GetProperty("skin").GetProperty("reason").GetString());
        foreach (var command in new[] { "step", "set --frame 0", "sheet --frames 0,1", "set --sequence 0", "set --skin 0", "set --mode textured" })
        {
            var parts = command.Split();
            var error = (await box.Request(parts[0], parts[1..])).Error(1, "missing_dependency");
            Assert.Equal(command.Contains("--skin") || command.Contains("--mode") ? "demoT.mdl" : "demo01.mdl",
                error.GetProperty("path").GetString());
        }
        await Replay(box, 1);
        await box.Ok("close");
    }

    [Fact]
    public async Task AbsoluteFramesUseMergedSequenceAndStepClampsEvenWhenLooping()
    {
        using var box = new Sandbox();
        await box.Open();
        await box.Ok("set", "--frame", "2.5", "--sequence", "Walk");
        foreach (var (amount, frame, clamped) in new (string?, double, bool)[]
                 { (null, 3.5, false), ("2", 4, true), ("-1", 3, false), ("-12", 0, true) })
        {
            var result = await box.Ok("step", amount == null ? [] : ["--frames", amount]);
            Assert.Equal(frame, result.GetProperty("frame").GetDouble());
            Assert.Equal(clamped, result.GetProperty("clamped").GetBoolean());
            Assert.Equal(1, result.GetProperty("sequence").GetInt32());
            if (frame == 4) Assert.Contains(result.GetProperty("warnings").EnumerateArray(),
                w => w.GetProperty("code").GetString() == "pose_incomplete");
            result.Image();
        }
        var error = (await box.Request("set", "--frame", "1", "--sequence", "Idle_Static")).Error(2, "frame_out_of_range");
        Assert.Equal("frame", error.GetProperty("field").GetString());
        Assert.Equal(0, error.GetProperty("min").GetDouble());
        Assert.Equal(0, error.GetProperty("max").GetDouble());
        Assert.Equal(6, error.Revision());
        await box.Ok("set", "--sequence", "3", "--frame", "1.5");
        await box.Ok("set", "--sequence", "Idle_Static");
        var state = await box.State(8);
        Assert.Equal(2, state.GetProperty("sequence").GetInt32());
        Assert.Equal(0, state.GetProperty("frame").GetDouble());
        await box.Ok("close");
    }

    [Fact]
    public async Task CapabilitiesIntersectSceneAndRendererAndMatchOperationErrors()
    {
        using var box = new Sandbox();
        await box.Open();
        var caps = await box.Ok("capabilities");
        Assert.Equal(1, caps.Revision());
        foreach (var command in "state capabilities inspect set step reset shot sheet close".Split())
            Assert.Contains(command, caps.GetProperty("commands").EnumerateArray().Select(e => e.GetString()));
        Assert.Equal(new[] { "bones", "model", "sequences" },
            caps.GetProperty("inspect").GetProperty("sections").EnumerateArray().Select(e => e.GetString()).Order());
        var features = caps.GetProperty("features");
        foreach (var (name, value, reason) in new[] { ("lod", "0", "backend_unsupported"), ("flex", "0=1", "model_missing") })
        {
            var feature = features.GetProperty(name);
            Assert.False(feature.GetProperty("available").GetBoolean());
            Assert.Equal(reason, feature.GetProperty("reason").GetString());
            var error = (await box.Request("set", "--" + name, value)).Error(1, "unsupported_feature");
            Assert.Equal(reason, error.GetProperty("reason").GetString());
        }
        var skin = features.GetProperty("skin");
        var outside = (await box.Request("set", "--skin", "2")).Error(2);
        Assert.Equal("skin", outside.GetProperty("field").GetString());
        foreach (var key in new[] { "min", "max" })
            Assert.Equal(skin.GetProperty(key).GetDouble(), outside.GetProperty(key).GetDouble());
        var overlays = features.GetProperty("overlay").GetProperty("values").EnumerateArray().Select(v => v.GetString()).ToArray();
        Assert.Contains("bones", overlays);
        Assert.DoesNotContain("hitboxes", overlays);
        var unavailable = (await box.Request("set", "--overlay", "bones,hitboxes", "--skin", "1")).Error(1, "unsupported_feature");
        Assert.Equal("backend_unsupported", unavailable.GetProperty("reason").GetString());
        Assert.Contains("hitboxes", unavailable.GetRawText());
        Assert.Equal(0, (await box.State(1)).GetProperty("skin").GetInt32());
        await box.Ok("set", "--overlay", string.Join(',', overlays));
        await box.Ok("close");
    }

    [Fact]
    public async Task FiltersAreCaseInsensitiveSubstringsAndPreserveOriginalIndexAndAvailability()
    {
        using var box = new Sandbox();
        await box.Open();
        var rows = (await box.Ok("inspect", "sequences", "--filter", "dLE_")).GetProperty("items");
        Assert.Equal(2, rows.GetArrayLength());
        Assert.Equal(0, rows[0].GetProperty("index").GetInt32());
        Assert.False(rows[0].GetProperty("available").GetBoolean());
        Assert.Equal("missing_dependency", rows[0].GetProperty("reason").GetString());
        Assert.Equal("demo01.mdl", rows[0].GetProperty("path").GetString());
        Assert.Equal(2, rows[1].GetProperty("index").GetInt32());
        Assert.Equal("Idle_Static", rows[1].GetProperty("name").GetString());
        Assert.Equal(1, rows[1].GetProperty("frameCount").GetInt32());
        Assert.Equal(0, rows[1].GetProperty("maxFrame").GetDouble());
        var walk = Assert.Single((await box.Ok("inspect", "sequences", "--filter", "alk")).GetProperty("items").EnumerateArray());
        Assert.Equal(.4, walk.GetProperty("duration").GetDouble());
        Assert.True(walk.GetProperty("looping").GetBoolean());
        Assert.Equal(10, walk.GetProperty("fps").GetDouble());
        var model = (await box.Ok("inspect", "model")).GetProperty("model");
        Assert.Equal(3, model.GetProperty("vertices").GetInt32());
        (await box.Request("inspect", "model", "--filter", "x")).Error(2);
        (await box.Request("set", "--sequence", "Idle_Missing")).Error(1, "missing_dependency");
        await box.State(1);
        await box.Ok("close");
    }

    [Fact]
    public async Task RejectAmbiguousNamesDuplicateAssignmentsAndInvalidNumbersBeforeRendering()
    {
        using var box = new Sandbox();
        await box.Open();
        foreach (string args in new[]
        {
            "--sequence Twin", "--sequence Wal", "--view front --yaw 0", "--view iso --roll 3", "--yaw 2 --yaw 3",
            "--bodygroup hat=cap --bodygroup 0=0", "--overlay none,bones", "--background #ABC", "--distance -1",
            "--target 1,2", "--pitch NaN", "--frame Infinity", "--yaw 1,25", "--from-json --skin 1"
        })
            (await box.Host(["set", "-s", box.Id, .. args.Split()], "{}")).Error(2);
        (await box.Request("step", "--frames", "0.5")).Error(2);
        foreach (string input in new[]
        {
            "[]", "{} {}", "{", "{\"skin\":1,\"skin\":0}", "{\"Skin\":1}", "{\"unknown\":1}", "{\"frame\":1e999}",
            "{\"bodygroups\":{\"0\":0,\"0\":1}}", "{\"overlay\":[\"none\",\"bones\"]}", "{\"view\":\"left\",\"pitch\":0}"
        })
            (await box.Host(["set", "-s", box.Id, "--from-json"], input)).Error(2);
        await box.State(1);
        Assert.Single(File.ReadAllLines(box.InRoot("renders")));
        await box.Ok("close");
    }
}

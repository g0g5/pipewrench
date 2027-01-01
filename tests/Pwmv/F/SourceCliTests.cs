using System.Text.Json;
using Pipewrench.Tests.Models;
using Pipewrench.Tests.Pwmv.A;
using Pipewrench.Tests.Pwmv.B;
using Pipewrench.Tests.Pwmv.D;

namespace Pipewrench.Tests.Pwmv.F;

public sealed class SourceCliTests
{
    private static int Count(JsonElement response, string code) => response.GetProperty("warnings").EnumerateArray()
        .Where(w => w.GetProperty("code").GetString() == code)
        .Sum(w => w.TryGetProperty("count", out var n) ? n.GetInt32() : 1);

    private static async Task<JsonElement[]> Rows(SourceCli cli, string section, params string[] args) =>
        (await cli.Ok(["inspect", section, .. args])).GetProperty("items").EnumerateArray().ToArray();

    [Theory]
    [InlineData(44, "sdk2013sp")]
    [InlineData(48, "sdk2013mp")]
    [InlineData(49, "sdk2013mp")]
    public async Task ProductionSessionPublishesMixedMaterialsAndRestoresStateAfterSheet(int version, string template)
    {
        using var files = Panels.Create(version, template);
        Panels.Material(files, "signal", "UnlitGeneric", "chart", "\"$unimplemented_panel_effect\" \"1\"");
        await using var cli = new SourceCli();
        var opened = (await cli.Open(files)).Json();
        opened.Image();
        Assert.Equal("source-managed", opened.GetProperty("backend").GetString());
        Assert.Equal(template, opened.GetProperty("baseline").GetString());
        var state = await cli.Ok("state");
        Assert.Equal(version, state.GetProperty("version").GetInt32());
        Assert.Equal("textured", state.GetProperty("settings").GetProperty("mode").GetString());
        var caps = (await cli.Ok("capabilities")).GetProperty("features");
        foreach (var feature in new[] { "skin", "lod", "frame" })
            Assert.Equal(1, caps.GetProperty(feature).GetProperty("max").GetDouble());
        Assert.True(caps.GetProperty("bodygroup").GetProperty("available").GetBoolean());
        Assert.Equal(2, (await Rows(cli, "skins")).Length);
        Assert.Equal(2, (await Rows(cli, "lods")).Length);
        Assert.Contains("single", Assert.Single(await Rows(cli, "bodygroups")).ToString(), StringComparison.OrdinalIgnoreCase);
        var model = (await cli.Ok("inspect", "model")).GetProperty("model");
        Assert.Equal(version, model.GetProperty("version").GetInt32());
        Assert.Contains("mug.dx90.vtx", model.GetProperty("dependencies").ToString());

        var custom = Assert.Single(await Rows(cli, "materials", "--filter", "uStOM"));
        Assert.Equal(1, custom.GetProperty("index").GetInt32());
        Assert.Equal("PanelShader", custom.GetProperty("shader").GetString(), ignoreCase: true);
        Assert.False(string.IsNullOrWhiteSpace(custom.GetProperty("program").GetString()));
        var missing = Assert.Single(await Rows(cli, "materials", "--filter", "broken"));
        Assert.Contains("absent.vtf", missing.ToString(), StringComparison.OrdinalIgnoreCase);
        var standard = Assert.Single(await Rows(cli, "materials", "--filter", "signal"));
        Assert.Contains("$unimplemented_panel_effect", standard.ToString(), StringComparison.OrdinalIgnoreCase);

        var front = await cli.Ok("set", "--view", "front", "--distance", "6", "--target", "0,0,0", "--fov", "90",
            "--background", "#133159");
        var shot = await cli.Ok("shot", "--size", "240x120");
        foreach (var result in new[] { opened, state, front, shot })
        {
            Assert.Equal(version == 49 ? 1 : 0, Count(result, "unverified_format"));
            Assert.Equal(2, Count(result, "material_fallback"));
            Assert.Equal(1, Count(result, "material_incomplete"));
        }
        SourceRenderTests.CheckPanels(PreviewPng.Read(shot.Image(240, 120), 240, 120));
        var sheet = await cli.Ok("sheet", "--skins", "1,0", "--size", "240x120", "--columns", "2");
        var pixels = PreviewPng.Read(sheet.Image(480, 120), 480, 120);
        pixels.Expect(40, 60, SourceRenderTests.Lit(0x24a848, 1.30));
        pixels.Expect(272, 45, 0xdc1824);
        var frames = await cli.Ok("sheet", "--frames", "0,1", "--size", "240x120", "--columns", "2");
        var motion = PreviewPng.Read(frames.Image(480, 120), 480, 120);
        motion.Expect(14, 45, 0x133159);
        motion.Expect(254, 45, 0xdc1824);
        var restored = await cli.Ok("state");
        Assert.Equal(2, restored.Revision());
        Assert.Equal(0, restored.GetProperty("skin").GetInt32());
        Assert.Equal(0, restored.GetProperty("frame").GetDouble());
        (await cli.Request("set", "--lod", "2")).Error(2);
        (await cli.Request("set", "--frame", "1.1")).Error(2, "frame_out_of_range");
        Assert.Equal(2, (await cli.Ok("state")).Revision());
        var next = await cli.Ok("set", "--bodygroup", "part=1", "--lod", "1", "--skin", "1");
        Assert.Equal(3, next.Revision());
        Assert.Equal(0, Count(next, "material_fallback"));
        Assert.Equal(0, Count(next, "material_incomplete"));
        var low = Assert.Single(await Rows(cli, "materials", "--filter", "cheap_swap"));
        Assert.Equal(3, low.GetProperty("index").GetInt32());
        var changed = PreviewPng.Read((await cli.Ok("shot", "--size", "240x120")).Image(240, 120), 240, 120);
        changed.Expect(112, 45, 0xc8bc28);
        changed.Expect(127, 74, 0x133159);
        changed.Expect(32, 45, 0x133159);
    }

    [Fact]
    public async Task AnimationInspectionAndOverlaysFollowCommittedFrameEvenWhenAllMaterialsFallBack()
    {
        using var files = PoseTests.Arm();
        await using var cli = new SourceCli();
        var opened = (await cli.Open(files)).Json();
        Assert.Equal(1, Count(opened, "material_fallback"));
        var sequence = Assert.Single(await Rows(cli, "sequences", "--filter", "IDLE"));
        Assert.Equal(2, sequence.GetProperty("frameCount").GetInt32());
        Assert.Equal(1, sequence.GetProperty("maxFrame").GetDouble());
        Assert.Equal(24, sequence.GetProperty("fps").GetDouble());
        Assert.Equal(1d / 24, sequence.GetProperty("duration").GetDouble(), 6);
        Assert.False(sequence.GetProperty("looping").GetBoolean());
        Assert.Contains("release", Assert.Single(await Rows(cli, "events")).ToString());
        Assert.Single(await Rows(cli, "hitboxes"));
        var before = Assert.Single(await Rows(cli, "bones", "--filter", "slide"));
        Assert.Equal(2, before.GetProperty("index").GetInt32());
        var tip = Assert.Single(await Rows(cli, "attachments", "--filter", "tip"));
        var moved = await cli.Ok("set", "--sequence", "idle", "--frame", "0.5", "--overlay", "bones,attachments,hitboxes");
        moved.Image();
        var now = Assert.Single(await Rows(cli, "bones", "--filter", "slide"));
        Assert.False(JsonElement.DeepEquals(before, now));
        Assert.False(JsonElement.DeepEquals(tip, Assert.Single(await Rows(cli, "attachments", "--filter", "tip"))));
        (await cli.Ok("sheet", "--frames", "0,1", "--size", "96x96")).Image(192, 96);
        Assert.True(JsonElement.DeepEquals(now, Assert.Single(await Rows(cli, "bones", "--filter", "slide"))));
        Assert.Equal(1, (await cli.Ok("step")).GetProperty("frame").GetDouble());
    }

    [Theory]
    [InlineData("sdk2013mp", false)]
    [InlineData("sdk2013sp", false)]
    [InlineData("sdk2013mp", true)]
    public async Task MissingDx90OrDamagedGeometryFailsBeforeSessionPublication(string template, bool corrupt)
    {
        using var files = Panels.Create(template: template);
        files.Files.Remove(ModelSet.Vtx);
        files.Add("models/demo/mug.dx11.vtx", StudioFile.Vtx());
        if (corrupt) files.Add(ModelSet.Vtx, StudioFile.BrokenVtx(true));
        await using var cli = new SourceCli();
        var error = (await cli.Open(files)).Error(1, corrupt ? "invalid_model" : "missing_dependency");
        Assert.Contains("mug.dx90.vtx", error.GetProperty("path").GetString());
        Assert.False(error.TryGetProperty("image", out _));
    }

    [Fact]
    public async Task MissingAnimationKeepsGeometryAndReportsOriginalSequence()
    {
        using var files = ModelSet.Source(D.Models.Source(external: true));
        await using var cli = new SourceCli();
        var opened = (await cli.Open(files)).Json();
        opened.Image();
        var settings = (await cli.Ok("state")).GetProperty("settings");
        Assert.False(settings.TryGetProperty("sequence", out _));
        Assert.False(settings.TryGetProperty("frame", out _));
        Assert.Equal("textured", settings.GetProperty("mode").GetString());
        var sequence = Assert.Single((await cli.Ok("inspect", "sequences")).GetProperty("items").EnumerateArray());
        Assert.Equal(0, sequence.GetProperty("index").GetInt32());
        Assert.False(sequence.GetProperty("available").GetBoolean());
        Assert.Equal("missing_dependency", sequence.GetProperty("reason").GetString());
        Assert.Equal(ModelSet.Ani, sequence.GetProperty("path").GetString());
        (await cli.Request("step")).Error(1, "missing_dependency");
        Assert.Equal(1, (await cli.Ok("state")).Revision());
    }
}

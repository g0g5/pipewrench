using System.Text.Json;

namespace Pipewrench.Tests.Pwmv.A;

public sealed class CommandRegressionTests
{
    [Theory]
    [InlineData("skin", 1)]
    [InlineData("sequence", 5)]
    public async Task NegativeIndicesReportTheSameModelRangeAsJson(string field, int maximum)
    {
        using var box = new Sandbox();
        await box.Open();
        var bounds = (await box.Ok("capabilities")).GetProperty("features").GetProperty(field);
        Assert.Equal(0, bounds.GetProperty("min").GetInt32());
        Assert.Equal(maximum, bounds.GetProperty("max").GetInt32());
        var json = (await box.Host(["set", "-s", box.Id, "--from-json"], $"{{\"{field}\":-1}}")).Error(2, "invalid_argument");
        var cli = (await box.Cli("set", "-s", box.Id, "--" + field, "-1", "--json")).Error(2, "invalid_argument");
        await box.State(1);
        await box.Ok("close");
        foreach (var error in new[] { json, cli })
        {
            Assert.Equal(field, error.GetProperty("field").GetString());
            foreach (string key in new[] { "min", "max" })
            {
                Assert.True(error.TryGetProperty(key, out var value), $"Missing {key} in {error}");
                Assert.Equal(bounds.GetProperty(key).GetDouble(), value.GetDouble());
            }
            Assert.Equal(1, error.Revision());
        }
        Assert.Single(File.ReadAllLines(box.InRoot("renders")));
    }

    [Theory]
    [InlineData("""{"yaw":"\ud800"}""")]
    [InlineData("""{"overlay":["\udfff"]}""")]
    public async Task UnpairedSurrogateInJsonIsAnInputErrorAndSessionRemainsUsable(string input)
    {
        using var box = new Sandbox();
        await box.Open();
        var before = await box.State(1);
        // Send the backslash escape literally. An unpaired UTF-16 code unit in the test
        // string itself would be replaced by the UTF-8 writer before reaching pwmv.
        var reply = await box.Host(["set", "-s", box.Id, "--from-json"], input);
        Assert.True(JsonElement.DeepEquals(before, await box.State(1)));
        Assert.Single(File.ReadAllLines(box.InRoot("renders")));
        await box.Ok("close");
        reply.Error(2, "invalid_argument");
    }

    [Fact]
    public async Task AFrameWarningDoesNotSuppressAnUnrelatedMaterialWithTheSameCode()
    {
        using var box = new Sandbox();
        box.Touch("material-fallbacks");
        box.Touch("frame-fallback");
        var opened = await box.Open();
        var state = await box.Ok("state");
        await box.Ok("close");
        foreach (var result in new[] { opened, state })
        {
            var warnings = result.GetProperty("warnings").EnumerateArray()
                .Where(w => w.GetProperty("code").GetString() == "material_fallback").ToArray();
            Assert.Contains(warnings, w => w.GetProperty("message").GetString() == "Missing base texture" &&
                w.GetProperty("path").GetString() == "trim.vtf");
            Assert.Contains(warnings, w => w.GetProperty("message").GetString() == "Unsupported shader");
        }
    }
}

// Run the same command checks against the recording renderer and B's actual WARP limits.
public sealed class RenderRegressionTests() : RenderRegressionCases(false);

[Trait("Category", "PwmvWarp")]
public sealed class WarpRegressionTests() : RenderRegressionCases(true);

public abstract class RenderRegressionCases(bool warp)
{
    [Fact]
    public async Task ExactlyTheAdvertisedCellLimitFitsInOneRow()
    {
        using var box = new Sandbox { UseWarp = warp };
        await box.Open();
        var sheet = (await box.Ok("capabilities")).GetProperty("sheet");
        int limit = sheet.GetProperty("maxCells").GetInt32();
        string views = string.Join(',', Enumerable.Repeat("front", limit));
        var result = await box.Ok("sheet", "--views", views, "--size", "1x1", "--columns", limit.ToString());
        Assert.Equal(limit, result.GetProperty("cells").GetArrayLength());
        result.Image(limit, 1);
        await box.State(1);
        await box.Ok("close");
    }

    [Fact]
    public async Task ExcessColumnsAreRejectedBeforeDrawingEvenWhenTheSheetFits()
    {
        using var box = new Sandbox { UseWarp = warp };
        await box.Open();
        var sheet = (await box.Ok("capabilities")).GetProperty("sheet");
        int limit = sheet.GetProperty("maxCells").GetInt32();
        Assert.True(limit + 1 <= sheet.GetProperty("maxWidth").GetInt32());
        string path = box.InRoot("too-wide.png");
        var result = await box.Cli("sheet", "-s", box.Id, "--views", "front", "--size", "1x1",
            "--columns", (limit + 1).ToString(), "-o", path, "--json");
        await box.State(1);
        await box.Ok("close");
        var error = result.Error(2, "invalid_argument");
        Assert.Equal("columns", error.GetProperty("field").GetString());
        Assert.Equal(1, error.GetProperty("min").GetInt32());
        Assert.Equal(limit, error.GetProperty("max").GetInt32());
        Assert.False(File.Exists(path));
        if (!warp) Assert.Single(File.ReadAllLines(box.InRoot("renders")));
    }

    [Theory]
    [InlineData("0,0", 1)]
    [InlineData("0,1", 2)]
    [InlineData("1,0,1", 2)]
    public async Task SheetCountsDistinctMaterialIndicesAcrossSamples(string skins, int affected)
    {
        using var box = new Sandbox { UseWarp = warp };
        box.Touch("material-fallbacks");
        await box.Open();
        await box.Ok("set", "--view", "front");
        var samples = skins.Split(',').Select(int.Parse).ToArray();
        var sheet = await box.Ok("sheet", "--skins", skins, "--columns", samples.Length.ToString(), "--size", "96x96");
        var state = await box.Ok("state");
        await box.Ok("close");
        Assert.Equal(samples, sheet.GetProperty("cells").EnumerateArray().Select(c => c.GetProperty("value").GetInt32()));
        string image = sheet.Image(96 * samples.Length, 96);
        if (warp)
        {
            for (int i = 0; i < samples.Length; i++)
                WarpTests.AssertColor(image, 96 * i + 48, 48, samples[i] == 0 ? 0xFF0000 : 0x00FF00);
        }
        else
        {
            var calls = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(image)).GetProperty("calls");
            Assert.Equal(samples, calls.EnumerateArray().Select(c => c.GetProperty("Skin").GetInt32()));
        }
        Assert.Equal(2, state.Revision());
        Assert.Equal(0, state.GetProperty("skin").GetInt32());
        Assert.Equal(1, Count(state));
        Assert.Equal(affected, Count(sheet));

        static int Count(JsonElement result)
        {
            var warning = Assert.Single(result.GetProperty("warnings").EnumerateArray(),
                w => w.GetProperty("code").GetString() == "material_fallback");
            Assert.Equal("Unsupported shader", warning.GetProperty("message").GetString());
            return warning.GetProperty("count").GetInt32();
        }
    }

    [Theory]
    [InlineData("1e80")]
    [InlineData("1e-80")]
    public async Task DistanceOutsidePositiveFloatRangeIsRejectedBeforeRendering(string value)
    {
        using var box = new Sandbox { UseWarp = warp };
        await box.Open();
        var before = await box.State(1);
        var feature = (await box.Ok("capabilities")).GetProperty("features").GetProperty("distance");
        var result = await box.Cli("set", "-s", box.Id, "--distance", value, "-o", "invalid.png", "--json");
        var after = await box.Ok("state");
        await box.Ok("close");
        var error = result.Error(2, "invalid_argument");
        Assert.Equal("distance", error.GetProperty("field").GetString());
        foreach (string key in new[] { "min", "max" })
            Assert.Equal(feature.GetProperty(key).GetDouble(), error.GetProperty(key).GetDouble());
        Assert.InRange(feature.GetProperty("max").GetDouble(), before.GetProperty("distance").GetDouble(), float.MaxValue);
        Assert.Equal(1, after.Revision());
        Assert.True(JsonElement.DeepEquals(before, after.GetProperty("settings")));
        Assert.False(File.Exists(box.InRoot("invalid.png")));
        if (!warp) Assert.Single(File.ReadAllLines(box.InRoot("renders")));
    }
}

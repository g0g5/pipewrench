using System.Text.Json;
using Pwmv.Tests.Session;

namespace Pwmv.Tests.Cli;

public sealed class ImageTests
{
    private static readonly (string Name, double Yaw, double Pitch)[] Views =
    [
        ("front", 0, 0), ("left", 90, 0), ("back", 180, 0), ("right", -90, 0),
        ("top", 0, 90), ("bottom", 0, -90), ("iso", -45, 35.264)
    ];

    private static JsonElement Trace(string file) => JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(file));

    [Fact]
    public async Task PresetsResetRollWithoutRefittingOrChangingTarget()
    {
        using var box = new Sandbox();
        await box.Open();
        int revision = 1;
        foreach (var (name, yaw, pitch) in Views)
        {
            await box.Ok("set", "--roll", "13", "--distance", "7", "--target", "-3,4,0");
            var set = await box.Ok("set", "--view", name);
            var settings = await box.State(revision += 2);
            Assert.False(settings.TryGetProperty("view", out _));
            Assert.Equal(yaw, settings.GetProperty("yaw").GetDouble(), 3);
            Assert.Equal(pitch, settings.GetProperty("pitch").GetDouble(), 3);
            Assert.Equal(0, settings.GetProperty("roll").GetDouble());
            var call = Trace(set.Image());
            Assert.Equal(yaw, call.GetProperty("Yaw").GetDouble(), 3);
            Assert.Equal(pitch, call.GetProperty("Pitch").GetDouble(), 3);
            Assert.Equal(0, call.GetProperty("Roll").GetDouble());
            Assert.Equal(7, call.GetProperty("Distance").GetDouble());
            Assert.Equal(new[] { -3, 4, 0 }, call.GetProperty("target").EnumerateArray().Select(v => v.GetInt32()));
        }
        Assert.Equal("1024x1024", Assert.Single(File.ReadAllLines(box.InRoot("fit"))));
        await box.Ok("close");
    }

    [Theory]
    [InlineData("views", "bottom,front,left", 2, 512, 512)]
    [InlineData("frames", "3,0,1.5,4,2", 3, 123, 80)]
    [InlineData("skins", "1,0", 1, 200, 125)]
    public async Task CellsMatchActualSamplingOrderAndRestoreBoneMatrices(string axis, string samples,
        int columns, int width, int height)
    {
        using var box = new Sandbox();
        await box.Open();
        await box.Ok("set", "--frame", "2.5", "--yaw", "23", "--roll", "5", "--skin", "green", "--distance", "14");
        var before = await box.State(2);
        double bone = await TransactionTests.BoneY(box);
        Assert.Equal(.375, bone, 5);
        string[] values = samples.Split(',');
        var options = new List<string> { "--" + axis, samples, "--if-revision", "2" };
        if (axis != "views") options.AddRange(["--size", $"{width}x{height}"]);
        if (axis == "skins") options.AddRange(["--columns", columns.ToString()]);
        var result = await box.Ok("sheet", options.ToArray());
        Assert.Equal(2, result.Revision());
        int rows = (values.Length + columns - 1) / columns;
        var composition = Trace(result.Image(width * columns, height * rows));
        Assert.Equal(columns, composition.GetProperty("columns").GetInt32());
        var calls = composition.GetProperty("calls");
        var cells = result.GetProperty("cells");
        Assert.Equal(values.Length, cells.GetArrayLength());
        Assert.Equal(values.Length, calls.GetArrayLength());
        for (int i = 0; i < values.Length; i++)
        {
            var cell = cells[i];
            Assert.Equal(i, cell.GetProperty("index").GetInt32());
            Assert.Equal(i % columns * width, cell.GetProperty("x").GetInt32());
            Assert.Equal(i / columns * height, cell.GetProperty("y").GetInt32());
            Assert.Equal(width, cell.GetProperty("width").GetInt32());
            Assert.Equal(height, cell.GetProperty("height").GetInt32());
            var call = calls[i];
            Assert.Equal(14, call.GetProperty("Distance").GetDouble());
            if (axis == "views")
            {
                var expected = Views.Single(v => v.Name == values[i]);
                Assert.Equal(values[i], cell.GetProperty("value").GetString());
                Assert.Equal(expected.Yaw, call.GetProperty("Yaw").GetDouble());
                Assert.Equal(expected.Pitch, call.GetProperty("Pitch").GetDouble());
                Assert.Equal(0, call.GetProperty("Roll").GetDouble());
            }
            else
            {
                Assert.Equal(double.Parse(values[i], System.Globalization.CultureInfo.InvariantCulture),
                    cell.GetProperty("value").GetDouble());
                Assert.Equal(23, call.GetProperty("Yaw").GetDouble());
                Assert.Equal(5, call.GetProperty("Roll").GetDouble());
            }
            Assert.Equal(axis == "frames" ? cell.GetProperty("value").GetDouble() : 2.5, call.GetProperty("Frame").GetDouble());
            Assert.Equal(axis == "skins" ? cell.GetProperty("value").GetInt32() : 1, call.GetProperty("Skin").GetInt32());
        }
        Assert.True(JsonElement.DeepEquals(before, await box.State(2)));
        Assert.Equal(bone, await TransactionTests.BoneY(box));
        (await box.Ok("shot")).Image();
        await box.Ok("close");
    }

    [Fact]
    public async Task ValidateLimitsForCellsAndWholeSheetBeforeAnyRenderOrAllocation()
    {
        using var box = new Sandbox();
        await box.Open();
        var caps = await box.Ok("capabilities");
        var image = caps.GetProperty("image");
        Assert.Equal(1100, image.GetProperty("maxWidth").GetInt32());
        Assert.Equal(1050, image.GetProperty("maxHeight").GetInt32());
        var sheet = caps.GetProperty("sheet");
        Assert.Equal(1600, sheet.GetProperty("maxWidth").GetInt32());
        Assert.Equal(1400, sheet.GetProperty("maxHeight").GetInt32());
        Assert.Equal(6, sheet.GetProperty("maxCells").GetInt32());
        Assert.Equal(new[] { "frames", "skins", "views" }, sheet.GetProperty("axes").EnumerateArray().Select(a => a.GetString()).Order());
        foreach (string args in new[]
        {
            "shot --size 1101x1", "shot --size 1x1051", "shot --size 0x512", "shot --size 2147483647x2147483647",
            "sheet", "sheet --views front --frames 1", "sheet --skins 0 --frames 1", "sheet --frames 0,,1",
            "sheet --views front --columns 0", "sheet --skins 0,1 --columns 2147483647", "sheet --frames 0,5",
            "sheet --frames 0,1,2,3,4,3,2 --size 1x1", "sheet --views left --size 1101x1",
            "sheet --skins 0,1 --size 801x8", "sheet --views front,top --size 12x701 --columns 1"
        })
        {
            var parts = args.Split();
            (await box.Request(parts[0], parts[1..])).Error(2);
        }
        Assert.Single(File.ReadAllLines(box.InRoot("renders")));
        (await box.Ok("shot", "--size", "1100x1050")).Image(1100, 1050);
        (await box.Ok("sheet", "--frames", "0,1,2,3", "--size", "800x700")).Image(1600, 1400);
        (await box.Ok("sheet", "--frames", "0,1,2,3,4,0", "--size", "8x9")).Image(24, 18);
        await box.State(1);
        await box.Ok("close");
    }
}

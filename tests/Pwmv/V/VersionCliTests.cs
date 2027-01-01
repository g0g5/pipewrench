using System.Text.Json;
using Pipewrench.Tests.Models;
using Pipewrench.Tests.Pwmv.A;
using Pipewrench.Tests.Pwmv.D;
using Pipewrench.Tests.Pwmv.F;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.V;

public sealed class VersionCliTests
{
    [Theory]
    [InlineData(10, true, false)]
    [InlineData(10, false, false)]
    [InlineData(44, true, false)]
    [InlineData(45, false, false)]
    [InlineData(46, true, false)]
    [InlineData(47, false, false)]
    [InlineData(48, true, true)]
    [InlineData(49, false, false)]
    [InlineData(49, true, true)]
    public async Task ProductionCliTracksTheSameMotionAcrossFormats(int version, bool gameInput, bool extended)
    {
        using var box = new Sandbox();
        bool gold = version == 10;
        string engine = gold ? "goldsrc" : "source";
        string template = gold ? "hl" : version <= 47 ? "sdk2013sp" : "sdk2013mp";
        string game = MovingSquare.Install(box, template, engine);
        string model = gold ? ModelSet.Guard : ModelSet.Mug;
        string local = Path.GetFullPath(model, gameInput ? game : box.InRoot("local mod"));
        string origin = local;
        if (gold)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(local)!);
            File.WriteAllBytes(local, MovingSquare.Gold());
        }
        else
        {
            var files = MovingSquare.SourceFiles(version, extended);
            if (gameInput) origin = MovingSquare.Pack(game, files);
            else
            {
                // The installed model has the same virtual name. Neither it nor its
                // mismatched geometry may displace the local model and companions.
                foreach (var (name, data) in files)
                {
                    var path = box.InRoot(Path.Combine("local mod", name));
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    File.WriteAllBytes(path, data);
                }
                files[model] = StudioFile.Header(50);
                files[ModelSet.Vvd] = StudioFile.Vvd(matching: false);
                MovingSquare.Pack(game, files);
            }
        }

        string input = gameInput ? "game:" + model : Path.GetRelativePath(box.Root, local);
        string[] profile = gold && !gameInput ? [] : ["-p", "test", "--game-dir", game];
        var opened = (await box.Cli(["open", "-i", input, .. profile, "--idle-timeout", "60", "--json"])).Json();
        var id = opened.GetProperty("session").GetString()!;
        async Task<JsonElement> Run(params string[] args) => (await box.Cli([.. args, "-s", id, "--json"])).Json();
        try
        {
            Assert.Equal(engine + "-managed", opened.GetProperty("backend").GetString());
            Assert.Equal(gold ? "hl25" : template, opened.GetProperty("baseline").GetString());
            opened.Image();
            CheckFormat(opened, version);
            var info = (await Run("inspect", "model")).GetProperty("model");
            Assert.Equal(version, info.GetProperty("version").GetInt32());
            Assert.Equal(2, info.GetProperty(gold ? "triangleCount" : "triangles").GetInt32());
            var source = info.GetProperty("origin");
            Assert.Equal(origin, source.GetProperty("path").GetString(), ignoreCase: true);
            if (gameInput && !gold) Assert.Equal(model, source.GetProperty("entry").GetString());
            var sequence = Assert.Single((await Run("inspect", "sequences")).GetProperty("items").EnumerateArray());
            Assert.Equal(3, sequence.GetProperty("frameCount").GetInt32());
            Assert.Equal(2, sequence.GetProperty("maxFrame").GetDouble());
            if (!gold)
            {
                var hitbox = Assert.Single((await Run("inspect", "hitboxes")).GetProperty("items").EnumerateArray());
                Assert.Equal("square", hitbox.GetProperty("name").GetString());
            }

            var front = await Run("set", "--view", "front", "--target", "0,0,0", "--distance", "8", "--fov", "90");
            CheckFrame(front, version, 0, 2);
            CheckFrame(await Run("step"), version, 1, 3);
            CheckFrame(await Run("step"), version, 2, 4);
            var back = await Run("step", "--frames", "-3");
            Assert.True(back.GetProperty("clamped").GetBoolean());
            CheckFrame(back, version, 0, 5);
            var state = await Run("state");
            CheckFormat(state, version);
            Assert.Equal(5, state.Revision());
            Assert.Equal(0, state.GetProperty("settings").GetProperty("frame").GetDouble());
        }
        finally { Assert.True((await Run("close")).GetProperty("closed").GetBoolean()); }
    }

    [Theory]
    [InlineData("sdk2013sp", "sdk2013sp", true)]
    [InlineData("ez2", "sdk2013mp", false)]
    public async Task PreviewSelectsVtxAndWarnsOncePerImageIncludingSheets(string template, string baseline, bool hasDx90)
    {
        using var box = new Sandbox();
        string game = MovingSquare.Install(box, template, "source");
        var files = MovingSquare.SourceFiles(49, extended: true);
        string dx11 = Path.ChangeExtension(ModelSet.Mug, ".dx11.vtx");
        files.Add(dx11, files[ModelSet.Vtx]);
        if (!hasDx90) files.Remove(ModelSet.Vtx);
        MovingSquare.Pack(game, files);

        var opened = (await box.Cli("open", "-i", "game:" + ModelSet.Mug, "-p", "test", "--game-dir", game,
            "--idle-timeout", "60", "--json")).Json();
        string id = opened.GetProperty("session").GetString()!;
        async Task<JsonElement> Run(params string[] args) => (await box.Cli([.. args, "-s", id, "--json"])).Json();
        try
        {
            var vtx = Assert.Single(opened.GetProperty("dependencies").EnumerateArray(),
                d => d.GetProperty("path").GetString()!.EndsWith(".vtx", StringComparison.OrdinalIgnoreCase));
            Assert.Equal(hasDx90 ? ModelSet.Vtx : dx11, vtx.GetProperty("origin").GetProperty("entry").GetString());
            var sheet = await Run("sheet", "--frames", "0,1,2", "--columns", "3", "--size", "96x96");
            sheet.Image(288, 96);
            Assert.Equal(1, sheet.Revision());
            var reset = await Run("reset");
            reset.Image();
            Assert.Equal(2, reset.Revision());
            foreach (var result in new[] { opened, sheet, reset, await Run("state") })
            {
                Assert.Equal(baseline, result.GetProperty("baseline").GetString());
                CheckFormat(result, 49);
            }
        }
        finally { Assert.True((await Run("close")).GetProperty("closed").GetBoolean()); }
    }

    private static void CheckFormat(JsonElement response, int version)
    {
        var warnings = response.GetProperty("warnings").EnumerateArray();
        Assert.Equal(version == 49 ? 1 : 0, warnings.Count(w => w.GetProperty("code").GetString() == "unverified_format"));
    }

    private static void CheckFrame(JsonElement result, int version, int frame, int revision)
    {
        Assert.Equal(revision, result.Revision());
        Assert.Equal(frame, result.GetProperty("frame").GetDouble());
        CheckFormat(result, version);
        var png = PreviewPng.Read(result.Image(), 1024, 1024);
        // Horizontal FOV 90 degrees at distance 8 projects one unit to 64 pixels.
        // Probe the interior of both triangles and both other possible positions.
        for (int i = 0; i < 3; i++)
        foreach (int offset in new[] { -30, 30 })
        {
            int x = 512 + offset, y = 640 - 128 * i + offset;
            if (i != frame) png.Expect(x, y, 0x30343b);
            else if (version != 10) png.Expect(x, y, 0x00cc00);
            else
            {
                var color = png.Rgb(x, y);
                Assert.Equal(0u, color & 0xff00ff);
                Assert.True((color & 0xff00) > 0x1400);
            }
        }
    }

    [Theory]
    [InlineData(6, "IDST", "unsupported_mdl_version")]
    [InlineData(2531, "IDST", "unsupported_mdl_version")]
    [InlineData(49, "IDST", "invalid_model")]
    [InlineData(50, "IDSQ", "invalid_model")]
    public async Task PackagedRootDistinguishesSignatureVersionAndBodyErrors(int version, string signature, string code)
    {
        using var box = new Sandbox();
        string game = MovingSquare.Install(box, "sdk2013mp", "source");
        MovingSquare.Pack(game, new() { [ModelSet.Mug] = StudioFile.Header(version, signature) });
        var result = await box.Cli("open", "-i", "game:" + ModelSet.Mug, "-p", "test", "--game-dir", game,
            "--idle-timeout", "10", "--json");
        var error = result.Error(1, code);
        Assert.False(error.TryGetProperty("session", out _));
        Assert.False(error.TryGetProperty("image", out _));
    }

    public static IEnumerable<object[]> UnsupportedVersions()
    {
        foreach (int version in new[] { int.MinValue, 0, 6, 9, 11, 27, 28, 29, 30, 31, 32, 35, 36, 37, 43,
                     50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 2531, int.MaxValue })
            yield return [version];
    }

    [Theory]
    [MemberData(nameof(UnsupportedVersions))]
    public async Task UnsupportedHeaderPrecedesProfileAndDependencyErrorsAndPublishesNothing(int version)
    {
        using var box = new Sandbox();
        var path = Path.Combine(box.DirectoryAt("models"), "unsupported.mdl");
        File.WriteAllBytes(path, version == 6 ? D.Models.Gold6() : StudioFile.Header(version));
        var result = await box.Cli("open", "-i", path, "-o", "unexpected.png", "--idle-timeout", "10", "--json");
        var error = result.Error(1, "unsupported_mdl_version");
        Assert.False(error.TryGetProperty("image", out _));
        Assert.False(error.TryGetProperty("session", out _));
        Assert.False(File.Exists(box.InRoot("unexpected.png")));
        Assert.Empty((await box.Cli("list", "--json")).Json().EnumerateArray());
    }
}

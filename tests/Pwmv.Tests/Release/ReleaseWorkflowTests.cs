using System.Text.Json;
using Pwmv.Tests.Cli;
using Pwmv.Tests.GoldSrc;
using Pwmv.Tests.Source;
using static Pwmv.Tests.Rendering.RenderFixture;
using Fixtures = Pwmv.Tests.Models.ModelFixtures;

namespace Pwmv.Tests.Release;

public sealed class ReleaseWorkflowTests
{
    private static readonly int[] DecompileOnly = [6, 27, 28, 29, 30, 31, 32, 35, 36, 37, 52, 53, 54, 55, 56, 58, 59, 2531];

    private static string[] Prepare(InstalledCli cli, int version)
    {
        if (version == 10)
        {
            var panel = new GoldFile([new(0x00cc00, Half: 1)]);
            panel.Channel(0, 0, 1, 0x0202, -2, 2);
            File.WriteAllBytes(cli.At("测试 面板.mdl"), panel.Bytes());
            return ["-i", "测试 面板.mdl"];
        }
        using var panels = Panels.Create(version);
        string game = cli.MakeDirectory("模拟 安装/content");
        string config = cli.MakeDirectory(".config/pipewrench");
        File.WriteAllText(Path.Combine(config, "profiles.toml"), $"""
            [profiles.lab]
            id = "lab"
            template = "sdk2013mp"
            [profiles.lab.snapshot]
            name = "Release"
            engine = "source"
            installDir = "{cli.At("模拟 安装").Replace('\\', '/')}"
            """);
        File.WriteAllText(Path.Combine(game, "gameinfo.txt"),
            "GameInfo { FileSystem { SearchPaths { Game \"|gameinfo_path|.\" } } }");
        foreach (var file in panels.Files.Values)
        {
            string path = Path.Combine(game, file.VirtualPath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var input = file.Open(default);
            using var output = File.Create(path);
            input.CopyTo(output);
        }
        // Use a different unlit color for each MDL version. The left panel is centred at Y = -4.
        File.WriteAllBytes(Path.Combine(game, "materials/lab/chart.vtf"), Panels.Texture(0x2050d0 + (version - 44) * 0x1000));
        return ["-p", "lab", "--game-dir", game, "-i", "game:" + panels.Root.VirtualPath];
    }

    [ReleaseTheory]
    [InlineData(Release.Tool, "pipewrench", "decompile")]
    [InlineData(Release.Aot, "pipewrench", "decompile")]
    [InlineData(Release.Framework, "pipewrench", "decompile")]
    [InlineData(Release.Tool, "pwmv", "open")]
    [InlineData(Release.Zip, "pwmv", "open")]
    public async Task InstalledCommandShowsHelp(string kind, string id, string command)
    {
        var help = await new InstalledCli(kind, id, "help").Run("--help");
        Assert.Equal(0, help.ExitCode);
        Assert.Empty(help.Stderr);
        Assert.Contains($"{id} {command}", help.Stdout);
    }

    public static IEnumerable<object[]> ViewerCases() =>
        from kind in new[] { Release.Tool, Release.DirectoryBuild, Release.Zip }
        from version in new[] { 10, 44, 45, 46, 47, 48, 49 }
        select new object[] { kind, version };

    [ReleaseTheory]
    [MemberData(nameof(ViewerCases))]
    public async Task InstalledViewerRendersAndReleasesSession(string kind, int version)
    {
        var cli = new InstalledCli(kind, "pwmv", "v" + version);
        string[] input = Prepare(cli, version);
        var opened = await cli.Ok(["open", .. input, "--idle-timeout", "60"]);
        string session = opened.GetProperty("session").GetString()!;
        Task<JsonElement> Request(params string[] args) => cli.Ok([.. args, "-s", session]);
        bool gold = version == 10;
        System.Diagnostics.Process? worker = null;
        try
        {
            Assert.Equal(1, opened.Revision());
            opened.Image();
            Assert.Equal(gold ? "goldsrc-managed" : "source-managed", opened.GetProperty("backend").GetString());
            Assert.Equal(gold ? "hl25" : "sdk2013mp", opened.GetProperty("baseline").GetString());
            Assert.Equal(session, Assert.Single((await cli.Ok("list")).EnumerateArray()).GetProperty("session").GetString());
            var initial = await Request("state");
            Assert.Equal(version, initial.GetProperty("version").GetInt32());
            Assert.Contains("shot", (await Request("capabilities")).GetProperty("commands").ToString());
            Assert.NotEmpty((await Request("inspect", "bones")).GetProperty("items").EnumerateArray());
            var updated = await Request("set", "--view", "front", "--target", "0,0,0", "--fov", "90",
                "--distance", gold ? "8" : "6", "--background", "#14283c", "--if-revision", "1");
            Assert.Equal(2, updated.Revision());
            updated.Image();
            (await cli.Run("reset", "-s", session, "--if-revision", "1", "--json")).Error(1, "revision_conflict");
            var shot = await Request("shot", "--size", "240x120", "-o", "预览 图/正面 图.png");
            Assert.Equal(2, shot.Revision());
            string path = shot.Image(240, 120);
            Assert.Equal(cli.At(@"预览 图\正面 图.png"), path, ignoreCase: true);
            foreach (var response in new[] { opened, initial, shot })
                Assert.Equal(version == 49, response.GetProperty("warnings").EnumerateArray()
                    .Any(w => w.GetProperty("code").GetString() == "unverified_format"));
            var pixels = PreviewPng.Read(path, 240, 120);
            pixels.Expect(0, 0, 0x14283c);
            if (gold)
            {
                // Width 240, horizontal FOV 90°, distance 8: Y +/-2 projects to x=90 and x=150.
                Assert.True((pixels.Rgb(90, 60) & 0x00ff00) > 0x006000);
                pixels.Expect(150, 60, 0x14283c);
            }
            else pixels.Expect(40, 60, (uint)(0x2050d0 + (version - 44) * 0x1000));
            Assert.Equal(3, (await Request("step")).Revision());
            var sheet = await Request("sheet", "--frames", "0,1", "--size", "240x120", "--columns", "2");
            var frames = PreviewPng.Read(sheet.Image(480, 120), 480, 120);
            frames.Expect(gold ? 150 : 14, 60, 0x14283c);
            Assert.NotEqual(0x14283cu, frames.Rgb(240 + (gold ? 150 : 14), 60));
            var reset = await Request("reset");
            Assert.Equal(4, reset.Revision());
            reset.Image();
            Assert.True(JsonElement.DeepEquals(initial.GetProperty("settings"), (await Request("state")).GetProperty("settings")));
            worker = cli.InspectWorker(session);
        }
        finally
        {
            using (worker)
            {
                Assert.True((await Request("close")).GetProperty("closed").GetBoolean());
                if (worker != null) await worker.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
            }
        }
        Assert.Empty((await cli.Ok("list")).EnumerateArray());
        (await cli.Run("state", "-s", session, "--json")).Error(1, "session_not_found");
        opened.Image(); // User-visible images survive close.
    }

    [ReleaseTheory]
    [InlineData(Release.Tool)]
    [InlineData(Release.DirectoryBuild)]
    [InlineData(Release.Zip)]
    public async Task UnsupportedInputsNeverPublishAnImageOrSession(string kind)
    {
        var cli = new InstalledCli(kind, "pwmv", "unsupported");
        foreach (int version in DecompileOnly.Concat([9, 11, 43, 50, 57, 60]))
        {
            File.WriteAllBytes(cli.At("test.mdl"), version == 6 ? Fixtures.Gold6() : StudioFile.Header(version));
            (await cli.Run("open", "-i", "test.mdl", "-o", "invalid.png", "--idle-timeout", "20", "--json"))
                .Error(1, "unsupported_mdl_version");
            Assert.False(File.Exists(cli.At("invalid.png")));
        }
        Assert.Empty((await cli.Ok("list")).EnumerateArray());
    }

    [ReleaseTheory]
    [InlineData(Release.Tool)]
    [InlineData(Release.Aot)]
    [InlineData(Release.Framework)]
    public async Task PipewrenchDecodesLzhamAndRecognizesAllDecompileVersions(string kind)
    {
        var cli = new InstalledCli(kind, "pipewrench", "legacy");
        if (kind == Release.Aot)
            Assert.Equal("pipewrench.exe", Path.GetFileName(Assert.Single(Directory.GetFiles(Release.Folder(kind)))));
        var install = await cli.Run("install-skill");
        Assert.Equal(0, install.ExitCode);
        Assert.Equal(File.ReadAllBytes(Path.Combine(Repository.Root, "src/Pipewrench.Cli/Skills/pipewrench/SKILL.md")),
            File.ReadAllBytes(cli.At(".agents/skills/pipewrench/SKILL.md")));
        // Compressed self-authored text from UpackTests.TitanfallDecodesCrowbarAlpha8BlockAfterPreloadAndRawBlock.
        Packages.Titanfall(cli.Work, Convert.FromBase64String("UAABAUFBpcGV3cmVuY29oIEFscAbAb3BCFKHNCGjfv63/v7xgH7+gH654wDAaR8/Lg=="), 2432);
        await cli.Ok("upack", "-i", "englishclient_map_dir.vpk", "-o", "解包");
        Assert.Equal("!CD" + string.Concat(Enumerable.Repeat("Pipewrench Alpha8!\n", 128)), File.ReadAllText(cli.At("解包/blocks.bin")));
        File.WriteAllBytes(cli.At("early.mdl"), Fixtures.Gold6());
        await cli.Ok("decompile", "-i", "early.mdl", "-o", "模型");
        Assert.Contains(Directory.GetFiles(cli.At("模型"), "*.smd", SearchOption.AllDirectories), f => File.ReadAllText(f).Contains("triangles"));
        var versions = DecompileOnly.Concat([10, 44, 45, 46, 47, 48, 49]).ToArray();
        string dir = cli.MakeDirectory("headers");
        foreach (int version in versions.Append(57)) File.WriteAllBytes(Path.Combine(dir, $"v{version}.mdl"), StudioFile.Header(version));
        var report = (await cli.Run("decompile", "-i", "headers", "-o", "reports", "--json")).Json(1);
        var codes = report.GetProperty("items").EnumerateArray().ToDictionary(row => row.GetProperty("version").GetInt32(),
            row => row.GetProperty("diagnostics")[0].GetProperty("code").GetString());
        foreach (int version in versions) Assert.NotEqual(codes[57], codes[version]);
    }
}

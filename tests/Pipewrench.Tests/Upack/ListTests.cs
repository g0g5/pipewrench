using System.Text.Json;
using Pipewrench.Assets;
using static Pipewrench.Testing.Packages;

namespace Pipewrench.Tests.Upack;

public sealed class ListTests : IDisposable
{
    private readonly PipewrenchCli cli = new();
    public void Dispose() => cli.Dispose();
    private string At(string name) => Path.Combine(cli.Root, name);

    private JsonElement[] List(string input, int packages, int entries, int failed = 0)
    {
        var result = cli.Run("upack", "-i", input, "--list", "--json");
        Assert.True(result.ExitCode == (failed == 0 ? 0 : 1), result.Stderr);
        var report = result.Json;
        Assert.Equal("upack", report.GetProperty("command").GetString());
        Assert.True(report.GetProperty("list").GetBoolean());
        Assert.Equal(At(input), report.GetProperty("input").GetString());
        Assert.False(report.TryGetProperty("output", out _));
        Assert.Empty(report.GetProperty("diagnostics").EnumerateArray());
        var summary = report.GetProperty("summary");
        Assert.Equal(packages, summary.GetProperty("total").GetInt32());
        Assert.Equal(packages - failed, summary.GetProperty("succeeded").GetInt32());
        Assert.Equal(failed, summary.GetProperty("failed").GetInt32());
        Assert.Equal(entries, summary.GetProperty("entries").GetInt32());
        var items = report.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(packages, items.Length);
        Assert.All(items, item =>
        {
            Assert.False(item.TryGetProperty("plannedOutputs", out _));
            Assert.False(string.IsNullOrEmpty(item.GetProperty("format").GetString()));
        });
        return items;
    }

    private static void Stored(JsonElement item, string input, params string[] paths)
    {
        Assert.Equal(input, item.GetProperty("input").GetString()!.Replace('\\', '/'));
        Assert.Equal("succeeded", item.GetProperty("status").GetString());
        Assert.Empty(item.GetProperty("diagnostics").EnumerateArray());
        var entries = item.GetProperty("entries").EnumerateArray();
        Assert.Equal(paths, entries.Select(e => e.GetProperty("path").GetString()));
        Assert.All(entries, e => Assert.Equal("stored", e.GetProperty("kind").GetString()));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void IndexListsLockedMissingAndOutOfRangeDataWithoutWriting(int version)
    {
        Vpk(At("pak_dir.vpk"), version, "", new Entry("z/locked.mdl", 4, Volume: 0),
            new Entry("a/missing.vmt", 4, Volume: 1), new Entry("short.txt", 100));
        using var locked = File.Open(At("pak_000.vpk"), FileMode.Create, FileAccess.Write, FileShare.None);

        Stored(Assert.Single(List("pak_dir.vpk", 1, 3)), "pak_dir.vpk",
            "z/locked.mdl", "a/missing.vmt", "short.txt");
        Assert.Equal(2, Directory.GetFileSystemEntries(cli.Root).Length);
    }

    [Theory]
    [InlineData(@"packs\pak_003.vpk", 1)]
    [InlineData("packs", 2)]
    public void NumberedArchiveWithOwnHeaderSurvivesSiblingIndex(string input, int packages)
    {
        Directory.CreateDirectory(At("packs"));
        Vpk(At("packs/pak_003.vpk"), 1, "own", new Entry("own.txt", 3));
        Vpk(At("packs/pak_dir.vpk"), 2, "other", new Entry("other.txt", 5));

        var items = List(input, packages, packages);
        Stored(items[0], "pak_003.vpk", "own.txt");
        if (packages == 2) Stored(items[1], "pak_dir.vpk", "other.txt");
    }

    [Theory]
    [InlineData(@"packs\pak_000.vpk")]
    [InlineData("packs")]
    public void LockedVolumeFallsBackToIndexForListingAndEmbeddedSelection(string input)
    {
        Directory.CreateDirectory(At("packs"));
        Vpk(At("packs/pak_dir.vpk"), 2, "ok", new Entry("local.txt", 2), new Entry("locked.txt", 4, Volume: 0));
        using var locked = File.Open(At("packs/pak_000.vpk"), FileMode.Create, FileAccess.Write, FileShare.None);

        Stored(Assert.Single(List(input, 1, 2)), "pak_dir.vpk", "local.txt", "locked.txt");
        var result = cli.Run("upack", "-i", input, "-o", "out", "--include", "local.txt");
        Assert.True(result.ExitCode == 0, result.Stderr);
        Assert.Equal("ok", File.ReadAllText(At("out/local.txt")));
    }

    [Theory]
    [InlineData("--list")]
    [InlineData("-o", "out", "--include", "other.txt")]
    public void LockedNumberedArchiveCannotFallBackToUnrelatedIndex(params string[] options)
    {
        const string input = "pak_003.vpk";
        Vpk(At(input), 1, "own", new Entry("own.txt", 3));
        Vpk(At("pak_dir.vpk"), 2, "other", new Entry("other.txt", 5));
        using var locked = File.Open(At(input), FileMode.Open, FileAccess.Read, FileShare.None);

        var result = cli.Run(["upack", "-i", input, "--json", .. options]);
        Assert.True(result.ExitCode == 1, result.Stdout);
        var item = Assert.Single(result.Json.GetProperty("items").EnumerateArray());
        Assert.Equal(input, item.GetProperty("input").GetString());
        Assert.Equal("failed", item.GetProperty("status").GetString());
        Assert.NotEmpty(item.GetProperty("diagnostics").EnumerateArray());
        Assert.False(Directory.Exists(At("out")));
    }

    [Fact]
    public void ScanGroupsVolumesOnceAndContinuesAfterBrokenIndex()
    {
        var folder = Directory.CreateDirectory(At("packs/sub")).FullName;
        File.WriteAllText(At("packs/ignored.txt"), "skip");
        Vpk(At("packs/broken.vpk"), 1, "", new Entry("bad.txt", 1));
        using (var file = File.OpenWrite(At("packs/broken.vpk"))) file.SetLength(file.Length - 1);
        Vtmb(At("packs/night.vpk"));
        Titanfall(folder, "AB"u8.ToArray(), 50);
        Vpk(At("packs/sub/game_fdr.fpx"), 1, "", new Entry("gfx/a.bmp", 4, Volume: 2));
        File.WriteAllText(At("packs/sub/game_002.fpx"), "data");
        Apk(At("packs/test.apk"), (@"z\one.txt", "a"), ("a.txt", "b"), ("z/one.txt", "c"));

        var items = List("packs", 5, 6, failed: 1);
        Assert.Equal("broken.vpk", items[0].GetProperty("input").GetString());
        Assert.Equal("failed", items[0].GetProperty("status").GetString());
        Assert.Empty(items[0].GetProperty("entries").EnumerateArray());
        Assert.NotEmpty(items[0].GetProperty("diagnostics").EnumerateArray());
        Stored(items[1], "night.vpk", "maps/night.bsp");
        Stored(items[2], "sub/englishclient_map_dir.vpk", "blocks.bin");
        Stored(items[3], "sub/game_fdr.fpx", "gfx/a.bmp");
        Stored(items[4], "test.apk", "z/one.txt", "a.txt", "z/one.txt");
    }

    [Fact]
    public void GmaDistinguishesGeneratedMetadataFromStoredFiles()
    {
        Gma(At("mod.gma"), "Map");
        var item = Assert.Single(List("mod.gma", 1, 2));
        var entries = item.GetProperty("entries").EnumerateArray()
            .ToDictionary(e => e.GetProperty("path").GetString()!, e => e.GetProperty("kind").GetString());
        Assert.Equal("generated", entries["addon.json"]);
        Assert.Equal("stored", entries["lua/init.lua"]);
        Assert.Single(Directory.GetFileSystemEntries(cli.Root));
    }

    [Fact]
    public void TerminalGroupsByPackageAndShowsSortedTreeWithCopyablePaths()
    {
        Directory.CreateDirectory(At("packs"));
        Apk(At("packs/a.apk"), ("b.txt", ""), ("z/c.txt", ""), ("a.txt", ""),
            (@"m\sub\d.txt", ""), ("m/a.txt", ""), ("a.txt", ""));
        Apk(At("packs/b.apk"), ("last.txt", ""));

        var result = cli.Run("upack", "--input", "packs", "--list");
        Assert.True(result.ExitCode == 0, result.Stderr);
        string[] expected = ["a.apk", "m/", "m/sub/", "m/sub/d.txt", "m/a.txt",
            "z/", "z/c.txt", "a.txt", "a.txt", "b.txt", "b.apk", "last.txt"];
        // Match the longest path on each line so a child does not count as its parent.
        var paths = expected.OrderByDescending(p => p.Length).ToArray();
        var lines = result.Stdout.Split('\n');
        Assert.Equal(expected, lines.Select(line => paths.FirstOrDefault(line.Contains)).OfType<string>());
        Assert.Equal(2, Directory.GetFiles(cli.Root, "*", SearchOption.AllDirectories).Length);
    }

    [Theory]
    [InlineData("upack", "-o", "out")]
    [InlineData("upack", "--dry-run")]
    [InlineData("upack", "--include", "item.txt")]
    [InlineData("decompile", "-o", "out")]
    public void RejectsIncompatibleListArguments(string command, params string[] extra)
    {
        Apk(At("game.apk"), ("item.txt", "ok"));
        var result = cli.Run([command, "-i", "game.apk", "--list", .. extra]);
        Assert.Equal(2, result.ExitCode);
        Assert.False(Directory.Exists(At("out")));
    }

    [Fact]
    public void CancelledListingReturnsInterruptExitCode()
    {
        Apk(At("game.apk"), ("item.txt", "ok"));
        Assert.Equal(130, AssetCommand.Run(["upack", "-i", At("game.apk"), "--list"],
            new PackageHandler(), new CancellationToken(canceled: true)));
    }
}

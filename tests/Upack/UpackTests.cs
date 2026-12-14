using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Pipewrench.Assets;
using static Pipewrench.Tests.Upack.Packages;

namespace Pipewrench.Tests.Upack;

public sealed class UpackTests : IDisposable
{
    private readonly Cli cli = new();
    public void Dispose() => cli.Dispose();

    private string At(string name) => Path.Combine(cli.Root, name);
    private string Read(string name) => File.ReadAllText(At("out/" + name));
    private void Put(string name, string data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(At(name))!);
        File.WriteAllText(At(name), data);
    }

    private JsonElement Run(string input, int exit = 0, bool preview = false, string output = "out")
    {
        var result = preview
            ? cli.Run("upack", "--input", input, "--output", output, "--dry-run", "--json")
            : cli.Run("upack", "-i", input, "-o", output, "--json");
        Assert.Equal(exit, result.ExitCode);
        var json = result.Json;
        Assert.Equal("upack", json.GetProperty("command").GetString());
        Assert.Equal(preview, json.GetProperty("dryRun").GetBoolean());
        Assert.Equal(At(input), json.GetProperty("input").GetString());
        Assert.Equal(Path.GetFullPath(At(output)), json.GetProperty("output").GetString());
        return json;
    }

    private static JsonElement[] Check(JsonElement result, int good, int partial, int failed, int files, int overwritten)
    {
        var summary = result.GetProperty("summary");
        string success = result.GetProperty("dryRun").GetBoolean() ? "planned" : "succeeded";
        var items = result.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(good + partial + failed, items.Length);
        Assert.Equal(items.Length, summary.GetProperty("total").GetInt32());
        foreach (var (key, count) in new[] { (success, good), ("partial", partial), ("failed", failed) })
        {
            Assert.Equal(count, summary.GetProperty(key).GetInt32());
            Assert.Equal(count, items.Count(i => i.GetProperty("status").GetString() == key));
        }
        foreach (var (key, count) in new[] { ("filesWritten", files), ("overwritten", overwritten) })
        {
            Assert.Equal(count, summary.GetProperty(key).GetInt32());
            Assert.Equal(count, items.Sum(i => i.GetProperty(key).GetInt32()));
        }
        foreach (var item in items)
        {
            var diagnostics = item.GetProperty("diagnostics").EnumerateArray();
            if (item.GetProperty("status").GetString() != success) Assert.NotEmpty(diagnostics);
            foreach (var diagnostic in diagnostics)
                Assert.False(string.IsNullOrWhiteSpace(diagnostic.GetProperty("code").GetString()));
            if (success == "planned") Assert.Equal(0, item.GetProperty("bytesWritten").GetInt64());
        }
        return items;
    }

    private static string[] Paths(JsonElement item, string key) =>
        item.GetProperty(key).EnumerateArray().Select(p => p.GetString()!.Replace('/', '\\')).Order().ToArray();

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void HeaderWinsOverNumberedFilenameAndPreloadMayBeTheEntireEntry(int version)
    {
        Vpk(At("pak_003.vpk"), version, "_body", new Entry("models/props/a.mdl", 4, 1, Preload: "head"),
            new Entry("root.txt", 0, Volume: 7, Preload: "only"));
        var item = Assert.Single(Check(Run("pak_003.vpk"), 1, 0, 0, 2, 0));
        Assert.Contains("vpk", item.GetProperty("format").GetString()!, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(12, item.GetProperty("bytesWritten").GetInt64());
        Assert.Equal("headbody", Read("models/props/a.mdl"));
        Assert.Equal("only", Read("root.txt"));
    }

    [Theory]
    [InlineData("packs/pak_dir.vpk")]
    [InlineData("packs/pak_000.vpk")]
    [InlineData("packs/pak_001.vpk")]
    [InlineData("packs")]
    public void EachEntryPointFindsTheWholeSplitPackageOnce(string input)
    {
        Put("packs/pak_000.vpk", "zero");
        Put("packs/pak_001.vpk", "!one");
        Vpk(At("packs/pak_dir.vpk"), 2, "in", new Entry("a.txt", 4, 0, 0, "pre"),
            new Entry("b.txt", 3, 1, 1), new Entry("c.txt", 2));
        input = input.Replace('/', '\\');
        var plan = Assert.Single(Check(Run(input, preview: true), 1, 0, 0, 0, 0));
        Assert.Equal(new[] { "a.txt", "b.txt", "c.txt" }, Paths(plan, "plannedOutputs"));
        Assert.Empty(Paths(plan, "plannedOverwrites"));
        Assert.False(Directory.Exists(At("out")));
        var item = Assert.Single(Check(Run(input), 1, 0, 0, 3, 0));
        Assert.Equal("pak_dir.vpk", item.GetProperty("input").GetString());
        Assert.Equal(12, item.GetProperty("bytesWritten").GetInt64());
        Assert.Equal("prezero", Read("a.txt"));
        Assert.Equal("one", Read("b.txt"));
        Assert.Equal("in", Read("c.txt"));
    }

    [Fact]
    public void FpxUsesItsOwnSignatureAndDirectorySuffix()
    {
        Put("game_002.fpx", "file");
        Vpk(At("game_fdr.fpx"), 1, "", new Entry("gfx/a.bmp", 4, 0, 2));
        var item = Assert.Single(Check(Run("game_002.fpx"), 1, 0, 0, 1, 0));
        Assert.Equal("game_fdr.fpx", item.GetProperty("input").GetString());
        Assert.Contains("fpx", item.GetProperty("format").GetString()!, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("file", Read("gfx/a.bmp"));
    }

    [Fact]
    public void BloodlinesHasItsDirectoryAtTheEnd()
    {
        Vtmb(At("pack.vpk"));
        Check(Run("pack.vpk"), 1, 0, 0, 1, 0);
        Assert.Equal("blood", Read("maps/night.bsp"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TitanfallUsesBlockOrderAndDoesNotPublishUndecodableData(bool corrupt)
    {
        Titanfall(cli.Root, "AB"u8.ToArray(), corrupt ? 50 : 2);
        Put("out/blocks.bin", "original");
        if (corrupt)
            Check(Run("client_map_004.vpk", 1), 0, 0, 1, 0, 0);
        else
            Check(Run("client_map_004.vpk"), 1, 0, 0, 1, 1);
        Assert.Equal(corrupt ? "original" : "!CDAB", Read("blocks.bin"));
        Assert.Single(Directory.GetFileSystemEntries(At("out")));
    }

    [Fact]
    public void TitanfallDecodesCrowbarAlpha8BlockAfterPreloadAndRawBlock()
    {
        // Crowbar 0.74 x86 lzham_compress_memory, dictionary log2 = 20.
        byte[] block = Convert.FromBase64String("UAABAUFBpcGV3cmVuY29oIEFscAbAb3BCFKHNCGjfv63/v7xgH7+gH654wDAaR8/Lg==");
        Titanfall(cli.Root, block, 2432);
        var item = Assert.Single(Check(Run("englishclient_map_dir.vpk"), 1, 0, 0, 1, 0));
        Assert.Equal(2435, item.GetProperty("bytesWritten").GetInt64());
        string expected = "!CD" + string.Concat(Enumerable.Repeat("Pipewrench Alpha8!\n", 128));
        Assert.Equal(Encoding.ASCII.GetBytes(expected), File.ReadAllBytes(At("out/blocks.bin")));
    }

    [Fact]
    public void GmaRebuildsMetadataAndTracksBothOverwritesInSortedOrder()
    {
        Directory.CreateDirectory(At("packs/B"));
        Directory.CreateDirectory(At("packs/a"));
        Gma(At("packs/B/first.GMA"), "Patch");
        Gma(At("packs/a/last.gma"), "Base");
        Put("out/addon.json", "old");
        var plan = Check(Run("packs", preview: true), 2, 0, 0, 0, 0);
        Assert.Equal(new[] { "addon.json" }, Paths(plan[0], "plannedOverwrites"));
        Assert.Equal(new[] { "addon.json", @"lua\init.lua" }, Paths(plan[1], "plannedOverwrites"));
        Assert.Equal("old", Read("addon.json"));
        Assert.Single(Directory.GetFileSystemEntries(At("out")));
        var items = Check(Run("packs"), 2, 0, 0, 4, 3);
        Assert.Equal(@"a\last.gma", items[0].GetProperty("input").GetString());
        Assert.Equal(@"B\first.GMA", items[1].GetProperty("input").GetString());
        Assert.Equal(1, items[0].GetProperty("overwritten").GetInt32());
        Assert.Equal(2, items[1].GetProperty("overwritten").GetInt32());
        foreach (var path in new[] { "addon.json", @"lua\init.lua" })
            Assert.Contains(items[1].GetProperty("diagnostics").EnumerateArray(),
                d => d.GetProperty("path").GetString() == path && d.GetProperty("previousInput").GetString() == @"a\last.gma");
        Assert.Equal("Patch", Read("lua/init.lua"));
        var json = Encoding.ASCII.GetBytes("{\r\n\"title\":\"Patch\",\r\n\"type\":\"map\"\r\n}");
        Assert.Equal(json, File.ReadAllBytes(At("out/addon.json")));
        Assert.Equal(json.Length + 5, items[1].GetProperty("bytesWritten").GetInt64());
    }

    [Fact]
    public void ApkKeepsDirectoryOrderCountsWritesAndIgnoresOutputSubtreeOnRerun()
    {
        Put("packs/readme.txt", "ignore");
        Put("packs/out/unrelated", "keep");
        Apk(At("packs/game.apk"), (@"nested\data.txt", "one"), ("NESTED/Data.txt", "two"), ("not.vpk", "raw"));
        for (int pass = 0; pass < 2; pass++)
        {
            var item = Assert.Single(Check(Run("packs", output: @"packs\out"), 1, 0, 0, 3, pass == 0 ? 1 : 3));
            Assert.Equal(9, item.GetProperty("bytesWritten").GetInt64());
            Assert.Equal("two", File.ReadAllText(At("packs/out/nested/data.txt")));
            Assert.Equal("raw", File.ReadAllText(At("packs/out/not.vpk")));
            Assert.Equal("keep", File.ReadAllText(At("packs/out/unrelated")));
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MissingVolumeAndBadHeaderDoNotPreventLaterPackage(bool preview)
    {
        Put("packs/a.apk", "PK\u0003\u0004android");
        Vpk(At("packs/b_dir.vpk"), 1, "x", new Entry("yes.txt", 1), new Entry("no.txt", 4, 0, 3),
            new Entry("missing.txt", 5, 4, 3));
        Apk(At("packs/c.apk"), ("last.txt", "ok"));
        var items = Check(Run("packs", 1, preview), 1, 1, 1, preview ? 0 : 2, 0);
        Assert.Equal("failed", items[0].GetProperty("status").GetString());
        Assert.Equal("partial", items[1].GetProperty("status").GetString());
        var diagnostics = items[1].GetProperty("diagnostics").GetRawText();
        Assert.Contains("b_003.vpk", diagnostics);
        Assert.Matches(@"\b2\b", diagnostics);
        if (preview)
            Assert.False(Directory.Exists(At("out")));
        else
        {
            Assert.Equal("x", Read("yes.txt"));
            Assert.Equal("ok", Read("last.txt"));
            Assert.Equal(2, Directory.GetFiles(At("out")).Length);
        }
    }

    [Fact]
    public void TruncatedEntryDoesNotReplaceExistingFileOrLeaveStageBehind()
    {
        Put("pak_000.vpk", "short");
        Vpk(At("pak_dir.vpk"), 1, "ok", new Entry("old.txt", 100, 0, 0, "pre"), new Entry("next.txt", 2));
        Put("out/old.txt", "keep");
        var item = Assert.Single(Check(Run("pak_dir.vpk", 1), 0, 1, 0, 1, 0));
        Assert.Equal(2, item.GetProperty("bytesWritten").GetInt64());
        Assert.Equal("keep", Read("old.txt"));
        Assert.Equal("ok", Read("next.txt"));
        Assert.Equal(2, Directory.GetFileSystemEntries(At("out")).Length);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RejectsEscapingAbsoluteAndConflictingPathsWithoutLosingSafeEntries(bool preview)
    {
        Put("out/dir/keep", "keep");
        Put("out/file", "file");
        Apk(At("game.apk"), ("../outside.txt", "bad"), (At("absolute.txt"), "bad"),
            ("dir", "bad"), ("file/child", "bad"), ("safe", "ok"));
        Check(Run("game.apk", 1, preview), 0, 1, 0, preview ? 0 : 1, 0);
        Assert.False(File.Exists(At("outside.txt")));
        Assert.False(File.Exists(At("absolute.txt")));
        Assert.Equal("keep", Read("dir/keep"));
        Assert.Equal("file", Read("file"));
        Assert.Equal(preview ? 2 : 3, Directory.GetFileSystemEntries(At("out")).Length);
        if (!preview) Assert.Equal("ok", Read("safe"));
    }

    [Fact]
    public void CannotOverwriteInputsOrDataVolumesWhenOutputIsAnAncestor()
    {
        Put("packs/b_000.vpk", "raw");
        Vpk(At("packs/b_dir.vpk"), 1, "", new Entry("copy.txt", 3, 0, 0));
        Apk(At("packs/a.apk"), ("packs/b_000.vpk", "bad"), ("packs/b_dir.vpk", "bad"));
        var original = File.ReadAllBytes(At("packs/b_dir.vpk"));
        Check(Run("packs", 1, output: "."), 1, 0, 1, 1, 0);
        Assert.Equal(original, File.ReadAllBytes(At("packs/b_dir.vpk")));
        Assert.Equal("raw", File.ReadAllText(At("packs/b_000.vpk")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EarlierPackageCannotSupplyMissingVolumeToLaterPackage(bool preview)
    {
        Directory.CreateDirectory(At("src"));
        Apk(At("src/a.apk"), (@"src\b_000.vpk", "new"));
        Vpk(At("src/b_dir.vpk"), 1, "", new Entry("copy.txt", 3, 0, 0));

        var items = Check(Run("src", 1, preview, output: "."), 0, 0, 2, 0, 0);

        Assert.Equal("a.apk", items[0].GetProperty("input").GetString());
        Assert.Equal("b_dir.vpk", items[1].GetProperty("input").GetString());
        Assert.Contains(items[1].GetProperty("diagnostics").EnumerateArray(),
            d => d.GetProperty("code").GetString() == "missing_volume" &&
                 d.GetProperty("path").GetString() == "b_000.vpk");
        if (preview)
            Assert.All(items, item => Assert.Empty(Paths(item, "plannedOutputs")));
        Assert.False(File.Exists(At("src/b_000.vpk")));
        Assert.False(File.Exists(At("copy.txt")));
    }

    private void Junctions(string target, params string[] links)
    {
        using var process = Process.Start(new ProcessStartInfo("pwsh")
        {
            WorkingDirectory = cli.Root,
            UseShellExecute = false,
            CreateNoWindow = true,
            Environment = { ["TARGET"] = At(target), ["LINKS"] = string.Join(';', links) },
            ArgumentList = { "-NoProfile", "-Command",
                "New-Item -ItemType Junction -Path ($env:LINKS -split ';') -Target $env:TARGET -ErrorAction Stop | Out-Null" }
        })!;
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);
    }

    [Theory]
    [InlineData("alias")]
    [InlineData(@"alias\base.vpk")]
    public void JunctionInputCannotWriteInPlaceThroughRealPath(string input)
    {
        Directory.CreateDirectory(At("src"));
        Vpk(At("src/base.vpk"), 1, "abc", new Entry("item.txt", 3));
        Junctions("src", "alias");

        var result = cli.Run("upack", "-i", input, "-o", "src");

        Assert.Equal(2, result.ExitCode);
        Assert.False(File.Exists(At("src/item.txt")));
    }

    [Fact]
    public void JunctionInputExcludesOutputSubtreeAtRealPath()
    {
        Directory.CreateDirectory(At("src/out"));
        Vpk(At("src/base.vpk"), 1, "abc", new Entry("item.txt", 3));
        Apk(At("src/out/old.apk"), ("unexpected.txt", "skip"));
        Junctions("src", "alias");

        var result = cli.Run("upack", "-i", "alias", "-o", @"src\out", "--json");

        Assert.Equal(0, result.ExitCode);
        var item = Assert.Single(Check(result.Json, 1, 0, 0, 1, 0));
        Assert.Equal("base.vpk", item.GetProperty("input").GetString());
        Assert.Equal("abc", File.ReadAllText(At("src/out/item.txt")));
        Assert.False(File.Exists(At("src/out/unexpected.txt")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ApkRejectsEntryPointingIntoHeaderAndKeepsLaterEntry(bool preview)
    {
        Apk(At("fairy.apk"), ("fairy.txt", "abc"), ("valid.txt", "ok"));
        using (var writer = new BinaryWriter(File.OpenWrite(At("fairy.apk"))))
        {
            // First directory entry: name length, NUL-terminated name, data offset.
            writer.BaseStream.Position = 16 + "abcok"u8.Length + sizeof(int) + "fairy.txt\0"u8.Length;
            writer.Write(0);
        }
        Put("out/fairy.txt", "original");

        var item = Assert.Single(Check(Run("fairy.apk", 1, preview), 0, 1, 0, preview ? 0 : 1, 0));

        Assert.Contains("fairy.txt", item.GetProperty("diagnostics").GetRawText());
        Assert.Equal("original", Read("fairy.txt"));
        if (preview)
        {
            Assert.Equal(new[] { "valid.txt" }, Paths(item, "plannedOutputs"));
            Assert.Empty(Paths(item, "plannedOverwrites"));
            Assert.False(File.Exists(At("out/valid.txt")));
        }
        else
        {
            Assert.Equal(2, item.GetProperty("bytesWritten").GetInt64());
            Assert.Equal("ok", Read("valid.txt"));
        }
    }

    [Fact]
    public void JunctionsNeitherExtendTheScanNorRedirectWrites()
    {
        Directory.CreateDirectory(At("packs"));
        Directory.CreateDirectory(At("out"));
        Directory.CreateDirectory(At("elsewhere"));
        Apk(At("elsewhere/hidden.apk"), ("hidden", "bad"));
        Apk(At("packs/test.apk"), ("link/escape", "bad"));
        Junctions("elsewhere", "packs/link", "out/link");
        Check(Run("packs", 1), 0, 0, 1, 0, 0);
        Assert.False(File.Exists(At("elsewhere/escape")));
        Assert.False(File.Exists(At("out/hidden")));
    }

    [Fact]
    public void FailedReplacementPreservesLockedFileAndCleansUp()
    {
        Put("out/locked", "old");
        Apk(At("game.apk"), ("before", "ok"), ("locked", "new"));
        using (File.Open(At("out/locked"), FileMode.Open, FileAccess.Read, FileShare.Read))
            Check(Run("game.apk", 1), 0, 1, 0, 1, 0);
        Assert.Equal("old", Read("locked"));
        Assert.Equal("ok", Read("before"));
        Assert.Equal(2, Directory.GetFileSystemEntries(At("out")).Length);
    }

    [Fact]
    public void NonPackageAndOrphanedVolumeAreReportedAsProcessingFailures()
    {
        Put("packs/file.txt", "ignore");
        Assert.Equal(1, cli.Run("upack", "-i", "packs", "-o", "out").ExitCode);
        Assert.Equal(1, cli.Run("upack", "-i", "packs/file.txt", "-o", "out").ExitCode);
        Put("packs/alone_004.vpk", "raw");
        var result = cli.Run("upack", "-i", "packs/alone_004.vpk", "-o", "out");
        Assert.Equal(1, result.ExitCode);
        Assert.Contains("alone_dir.vpk", result.Stderr);
        Assert.False(Directory.Exists(At("out")));
    }

    [Fact]
    public void TerminalSummaryNamesThePackageAndOutputRoot()
    {
        Apk(At("sample.apk"), ("sample.txt", "twelve bytes"));
        var result = cli.Run("upack", "--input", "sample.apk", "--output", "out");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("sample.apk", result.Stdout);
        Assert.Contains("12", result.Stdout);
        Assert.Contains(At("out"), result.Stdout);
    }

    [Theory]
    [InlineData("a", "a/b")]
    [InlineData("a/b", "a")]
    public void PreviewDetectsPlannedFileDirectoryConflictsInBothOrders(string first, string second)
    {
        Directory.CreateDirectory(At("packs"));
        Apk(At("packs/1.apk"), (first, "keep"));
        Apk(At("packs/2.apk"), (second, "conflict"));

        var actual = Check(Run("packs", 1, output: "actual"), 1, 0, 1, 1, 0);
        Assert.Equal("failed", actual[1].GetProperty("status").GetString());
        Assert.Equal("keep", File.ReadAllText(At("actual/" + first)));

        var plan = Check(Run("packs", 1, preview: true), 1, 0, 1, 0, 0);
        Assert.False(Directory.Exists(At("out")));
        Assert.Equal(new[] { first.Replace('/', '\\') }, Paths(plan[0], "plannedOutputs"));
        Assert.Empty(Paths(plan[1], "plannedOutputs"));
        Assert.Equal("failed", plan[1].GetProperty("status").GetString());
        Assert.Contains(plan[1].GetProperty("diagnostics").EnumerateArray(),
            d => d.GetProperty("path").GetString()!.Replace('\\', '/') == second);
    }

    [Fact]
    public void JsonSwitchCannotSupplyMissingOutputDirectory()
    {
        Apk(At("sample.apk"), ("item", "content"));
        var result = cli.Run("upack", "-i", "sample.apk", "-o", "--json");
        Assert.Equal(2, result.ExitCode);
        Assert.False(Directory.Exists(At("--json")));
    }

    private sealed class CancelDuringWrite(CancellationTokenSource cancellation) : IAssetHandler
    {
        public List<string> Started { get; } = [];
        public bool Supports(string extension) => extension == ".apk";
        public IEnumerable<string> Group(IReadOnlyList<string> files) => files;

        public void Process(AssetTask task)
        {
            Started.Add(Path.GetFileName(task.Source));
            task.Write("first", stream => stream.Write("complete"u8));
            task.Write("second", stream =>
            {
                stream.Write("incomplete"u8);
                cancellation.Cancel();
            });
        }
    }

    [Fact]
    public void CancellationDuringWriteKeepsPublishedFilesCleansStageAndStopsBatch()
    {
        Directory.CreateDirectory(At("packs"));
        Apk(At("packs/1.apk"), ("first", "complete"), ("second", "incomplete"));
        Apk(At("packs/2.apk"), ("next", "skip"));
        Put("out/second", "original");
        using var cancellation = new CancellationTokenSource();
        var handler = new CancelDuringWrite(cancellation);

        int exit = AssetCommand.Run(["upack", "-i", At("packs"), "-o", At("out")], handler, cancellation.Token);

        Assert.Equal(130, exit);
        Assert.Equal(new[] { "1.apk" }, handler.Started);
        Assert.Equal("complete", Read("first"));
        Assert.Equal("original", Read("second"));
        Assert.Equal(2, Directory.GetFileSystemEntries(At("out")).Length);
    }

    [Fact]
    public void RejectsMissingArgumentsMissingInputAndInPlaceWrites()
    {
        Directory.CreateDirectory(At("packs"));
        Apk(At("packs/game.apk"), ("file", "raw"));
        Assert.Equal(2, cli.Run("upack", "-i", "packs").ExitCode);
        Assert.Equal(2, cli.Run("upack", "-o", "out").ExitCode);
        Assert.Equal(2, cli.Run("upack", "-i", "missing", "-o", "out").ExitCode);
        Assert.Equal(2, cli.Run("upack", "-i", "packs", "-o", "./PACKS").ExitCode);
        Assert.Equal(2, cli.Run("upack", "-i", "packs/game.apk", "-o", "packs/.").ExitCode);
        Assert.False(File.Exists(At("packs/file")));
    }
}

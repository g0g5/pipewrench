using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Pipewrench.Assets;
using static Pipewrench.Testing.Packages;

namespace Pipewrench.Tests.Upack;

public sealed class UpackTests : IDisposable
{
    private readonly PipewrenchCli cli = new();
    public void Dispose() => cli.Dispose();

    private string At(string name) => Path.Combine(cli.Root, name);
    private string Read(string name) => File.ReadAllText(At("out/" + name));
    private void Put(string name, string data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(At(name))!);
        File.WriteAllText(At(name), data);
    }

    private JsonElement Run(string input, int exit = 0, bool preview = false, string output = "out",
        params string[] includes)
    {
        var options = includes.SelectMany(path => new[] { "--include", path });
        var result = preview
            ? cli.Run(["upack", "--input", input, "--output", output, "--dry-run", "--json", .. options])
            : cli.Run(["upack", "-i", input, "-o", output, "--json", .. options]);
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

    private JsonElement Include(string input, int exit, params string[] selectors)
    {
        var result = cli.Run(["upack", "-i", input, "-o", "out", "--json",
            .. selectors.SelectMany(path => new[] { "--include", path })]);
        Assert.True(result.ExitCode == exit, result.Stderr);
        return result.Json;
    }

    [Fact]
    public void ListedFileAndOverlappingSubtreesKeepOriginalPathsAndEntryOrder()
    {
        Apk(At("game.apk"), (@"Models\Chair.mdl", "chair"), ("Models/Chair.mdl.bak", "skip"),
            ("Mat/Chair/a.vmt", "base"), (@"Mat\Chair\Sub\b.vtf", "tex"),
            ("Mat/Chair/a.vmt", "patch"), ("Mat/Chair_old/c.vmt", "skip"));
        var listing = cli.Run("upack", "-i", "game.apk", "--list", "--json").Json;
        string model = listing.GetProperty("items")[0].GetProperty("entries")[0].GetProperty("path").GetString()!;

        var report = Include("game.apk", 0, model, @"mat\CHAIR\", "Mat/Chair/Sub/", "mat/chair/sub/b.vtf");
        Assert.Empty(report.GetProperty("diagnostics").EnumerateArray());
        Check(report, 1, 0, 0, 4, 1);
        Assert.Equal("patch", Read("Mat/Chair/a.vmt"));
        Assert.Equal("tex", Read("Mat/Chair/Sub/b.vtf"));
        Assert.Equal("chair", Read(model));
        Assert.Equal(new[] { "Mat/Chair/Sub/b.vtf", "Mat/Chair/a.vmt", "Models/Chair.mdl" },
            Directory.GetFiles(At("out"), "*", SearchOption.AllDirectories)
                .Select(p => Path.GetRelativePath(At("out"), p).Replace('\\', '/')).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void BatchWarnsOnlyForGloballyUnmatchedSelectorsAndKeepsOverwriteOrder()
    {
        Directory.CreateDirectory(At("packs"));
        Apk(At("packs/a.apk"), ("same.txt", "a"));
        Apk(At("packs/b.apk"), ("unrelated.txt", "skip"));
        Apk(At("packs/c.apk"), ("same.txt", "c"), ("only.txt", "last"));

        var report = Include("packs", 0, "SAME.txt", "only.txt", "missing.txt");
        var warning = Assert.Single(report.GetProperty("diagnostics").EnumerateArray());
        Assert.Equal("unmatched_include", warning.GetProperty("code").GetString());
        Assert.Contains("missing.txt", warning.GetRawText());
        Assert.Equal(3, report.GetProperty("summary").GetProperty("filesWritten").GetInt32());
        Assert.Equal(1, report.GetProperty("summary").GetProperty("overwritten").GetInt32());
        var diagnostics = report.GetProperty("items").EnumerateArray().SelectMany(i => i.GetProperty("diagnostics").EnumerateArray());
        Assert.Equal("a.apk", Assert.Single(diagnostics).GetProperty("previousInput").GetString());
        Assert.Equal("c", Read("same.txt"));
        Assert.Equal("last", Read("only.txt"));
        Assert.False(File.Exists(At("out/unrelated.txt")));
    }

    [Fact]
    public void NoMatchesAcrossBatchCreatesNothingAndRequiresTrailingSeparatorForSubtrees()
    {
        Directory.CreateDirectory(At("packs"));
        Apk(At("packs/a.apk"), ("dir/child.txt", "skip"));
        Apk(At("packs/b.apk"), ("file.txt", "skip"));

        var report = Include("packs", 1, "dir", "file.txt/");
        Assert.Contains(report.GetProperty("diagnostics").EnumerateArray(),
            d => d.GetProperty("code").GetString() == "no_matches");
        Assert.False(Directory.Exists(At("out")));
    }

    [Theory]
    [InlineData("bad.apk", "processing_error")]
    [InlineData("pak_dir.vpk", "missing_volume")]
    public void UnreadableIndexOrMatchedButUnavailableEntryIsNotNoMatches(string input, string code)
    {
        if (input.EndsWith(".apk")) Put(input, "bad");
        else Vpk(At(input), 1, "", new Entry("item.txt", 5, Volume: 1));

        var report = Include(input, 1, "item.txt");
        Assert.Contains(report.GetProperty("items")[0].GetProperty("diagnostics").EnumerateArray(),
            d => d.GetProperty("code").GetString() == code);
        Assert.DoesNotContain("no_matches", report.GetRawText());
        Assert.False(Directory.Exists(At("out")));
    }

    [Theory]
    [InlineData("--list", "--include", "../x")]
    [InlineData("--include=../x")]
    [InlineData("--include", "../x", "--unknown")]
    public void InvalidIncludePrecedesLaterArgumentChecks(params string[] args)
    {
        var result = cli.Run(["upack", "-i", "game.apk", "--json", .. args]);
        Assert.Equal(2, result.ExitCode);
        const string message = "Invalid --include: Invalid output path component: ..";
        Assert.Equal(message, result.Stderr.Trim());
        Assert.Equal(message, result.Json.GetProperty("error").GetString());
    }

    [Fact]
    public void EmptySelectionCannotOverwriteExistingFiles()
    {
        Apk(At("game.apk"), ("item", "replacement"));
        Put("out/item", "original");
        Assert.Throws<ArgumentException>(() =>
            AssetOperations.Extract(new(At("game.apk"), At("out"), Includes: [])));
        Assert.Equal("original", Read("item"));
    }

    [Fact]
    public void IncludeIsOnlyForUpack()
    {
        Put("model.mdl", "bad");
        Assert.Equal(2, cli.Run("decompile", "-i", "model.mdl", "-o", "out", "--include", "file").ExitCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("/root")]
    [InlineData(@"C:\root")]
    [InlineData(".")]
    [InlineData(@"dir\..\file")]
    [InlineData("dir/./file")]
    [InlineData("dir//file")]
    public void InvalidIncludeRejectsWholeCommandBeforeWriting(string invalid)
    {
        Apk(At("game.apk"), ("file", "ok"));
        Assert.Equal(2, cli.Run("upack", "-i", "game.apk", "-o", "out", "--include", "file", "--include", invalid).ExitCode);
        Assert.False(Directory.Exists(At("out")));
    }

    [Theory]
    [InlineData(@"packs\pak_003.vpk")]
    [InlineData("packs")]
    public void IncludeFindsNumberedArchiveEvenBesideUnrelatedIndex(string input)
    {
        Directory.CreateDirectory(At("packs"));
        Vpk(At("packs/pak_003.vpk"), 1, "own", new Entry("own.txt", 3));
        Vpk(At("packs/pak_dir.vpk"), 2, "other", new Entry("other.txt", 5));
        var report = Include(input, 0, "own.txt");
        Assert.Equal(1, report.GetProperty("summary").GetProperty("filesWritten").GetInt32());
        Assert.Equal("own", Read("own.txt"));
    }

    [Fact]
    public void ListedDashPrefixedFileCanBeSelectedVerbatim()
    {
        Apk(At("game.apk"), ("-chair.mdl", "chair"), ("skip.txt", "skip"));
        var listing = cli.Run("upack", "-i", "game.apk", "--list", "--json").Json;
        string name = listing.GetProperty("items")[0].GetProperty("entries")[0].GetProperty("path").GetString()!;
        Assert.Equal("-chair.mdl", name);
        Check(Include("game.apk", 0, name), 1, 0, 0, 1, 0);
        Assert.Equal("chair", Read(name));
    }

    [Fact]
    public void JsonSwitchCannotSupplyMissingIncludeValue()
    {
        Apk(At("game.apk"), ("--json", "skip"));
        Assert.Equal(2, cli.Run("upack", "-i", "game.apk", "-o", "out", "--include", "--json").ExitCode);
        Assert.False(Directory.Exists(At("out")));
    }

    [Theory]
    [InlineData("pick/zero.txt", true, false)]
    [InlineData("pick/one.txt", false, true)]
    [InlineData("pick/", true, true)]
    public void SelectionLimitsVolumesRangesDiagnosticsAndOverwrites(string selector, bool zero, bool one)
    {
        Put("pak_000.vpk", "zero");
        Vpk(At("pak_dir.vpk"), 2, "", new Entry("pick/zero.txt", 4, Volume: 0),
            new Entry("pick/one.txt", 3, Volume: 1), new Entry("other.txt", 3, Volume: 1),
            new Entry("truncated.txt", 99, Volume: 0));
        Put("out/pick/zero.txt", "old");
        Put("out/other.txt", "keep");
        List<string> dependencies = [];
        if (zero) dependencies.Add("pak_000.vpk");
        if (one) dependencies.Add("pak_001.vpk");
        foreach (bool preview in new[] { true, false })
        {
            var report = Run("pak_dir.vpk", one ? 1 : 0, preview, includes: [selector]);
            int writes = !preview && zero ? 1 : 0;
            var item = Assert.Single(Check(report, one ? 0 : 1, zero && one ? 1 : 0, zero ? 0 : 1, writes, writes));
            Assert.Empty(report.GetProperty("diagnostics").EnumerateArray());
            Assert.Equal(dependencies, Paths(item, "dependencies"));
            var diagnostics = item.GetProperty("diagnostics").EnumerateArray();
            if (one)
            {
                var issue = Assert.Single(diagnostics);
                Assert.Equal("missing_volume", issue.GetProperty("code").GetString());
                Assert.Equal("pak_001.vpk", issue.GetProperty("path").GetString());
                Assert.Equal(1, issue.GetProperty("affectedEntries").GetInt32());
            }
            else Assert.Empty(diagnostics);
            if (preview)
            {
                string[] expected = zero ? [@"pick\zero.txt"] : [];
                Assert.Equal(expected, Paths(item, "plannedOutputs"));
                Assert.Equal(expected, Paths(item, "plannedOverwrites"));
            }
            Assert.Equal(writes == 1 ? "zero" : "old", Read("pick/zero.txt"));
            Assert.Equal("keep", Read("other.txt"));
            Assert.False(File.Exists(At("out/pick/one.txt")));
        }
    }

    [Theory]
    [InlineData("lua/init.lua", "lua/init.lua", 1)]
    [InlineData("lua/init.lua", "addon.json", 1)]
    [InlineData("addon.json", "addon.json", 2)]
    public void GmaGeneratesOnlySelectedMetadataBeforeSameNamedStoredEntry(string stored, string selected, int writes)
    {
        Gma(At("mod.gma"), "Map", stored);
        var plan = Assert.Single(Check(Run("mod.gma", preview: true, includes: [selected]), 1, 0, 0, 0, 0));
        Assert.Equal(Enumerable.Repeat(selected.Replace('/', '\\'), writes), Paths(plan, "plannedOutputs"));
        Assert.Equal(writes - 1, Paths(plan, "plannedOverwrites").Length);
        Assert.False(Directory.Exists(At("out")));
        Check(Include("mod.gma", 0, selected), 1, 0, 0, writes, writes - 1);
        if (selected == stored) Assert.Equal("Map", Read(selected));
        else Assert.Equal("Map", JsonSerializer.Deserialize<JsonElement>(Read(selected)).GetProperty("title").GetString());
        Assert.Single(Directory.GetFiles(At("out"), "*", SearchOption.AllDirectories));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SelectionStillProtectsUnselectedCompanionsAndRejectsSelectedTraversal(bool preview)
    {
        Directory.CreateDirectory(At("src"));
        Apk(At("src/a.apk"), ("src/b_000.vpk", "bad"), ("src/../escape", "bad"),
            ("ignored/../other", "skip"), ("src/safe.txt", "ok"));
        Vpk(At("src/b_dir.vpk"), 1, "", new Entry("skip.txt", 3, Volume: 0));

        var report = Run("src", 1, preview, output: ".", includes: ["src/"]);
        var item = report.GetProperty("items")[0];
        Assert.Equal("partial", item.GetProperty("status").GetString());
        var rejected = item.GetProperty("diagnostics").EnumerateArray()
            .Select(d => d.GetProperty("path").GetString()!.Replace('/', '\\')).Order(StringComparer.Ordinal);
        Assert.Equal(new[] { @"src\..\escape", @"src\b_000.vpk" }, rejected);
        if (preview) Assert.Equal(new[] { @"src\safe.txt" }, Paths(item, "plannedOutputs"));
        else Assert.Equal("ok", File.ReadAllText(At("src/safe.txt")));
        Assert.False(File.Exists(At("src/b_000.vpk")));
        Assert.False(File.Exists(At("escape")));
        Assert.False(File.Exists(At("other")));
    }

    public static IEnumerable<object[]> SignatureCollisions =>
        from extension in new[] { "vpk", "fpx" }
        from scan in new[] { false, true }
        from mode in new[] { "list", "include", "full" }
        select new object[] { extension, scan, mode };

    [Theory]
    [MemberData(nameof(SignatureCollisions))]
    public void ReferencedDataWithArchiveSignatureBelongsToOnePackage(string extension, bool scan, string mode)
    {
        Directory.CreateDirectory(At("packs"));
        string index = extension == "vpk" ? "pak_dir.vpk" : "pak_fdr.fpx";
        string volume = Path.Combine("packs", "pak_000." + extension);
        // FPX even has a plausible v1 header and tree length, but an unterminated directory.
        byte[] data = extension == "vpk" ? [0x34, 0x12, 0xaa, 0x55]
            : [0x32, 0x41, 0xff, 0x33, 1, 0, 0, 0, 64, 0, 0, 0, .. Enumerable.Repeat((byte)'x', 64)];
        File.WriteAllBytes(At(volume), data);
        Vpk(At("packs/" + index), 1, "", new Entry("one.bin", data.Length, Volume: 0));

        string input = scan ? "packs" : volume;
        var result = mode switch
        {
            "list" => cli.Run("upack", "-i", input, "--list", "--json"),
            "include" => cli.Run("upack", "-i", input, "-o", "out", "--include", "one.bin", "--json"),
            _ => cli.Run("upack", "-i", input, "-o", "out", "--json")
        };
        Assert.True(result.ExitCode == 0, result.Stderr);
        var item = Assert.Single(result.Json.GetProperty("items").EnumerateArray());
        Assert.Equal(index, item.GetProperty("input").GetString());
        if (mode == "list")
            Assert.Equal("one.bin", Assert.Single(item.GetProperty("entries").EnumerateArray()).GetProperty("path").GetString());
        else Assert.Equal(data, File.ReadAllBytes(At("out/one.bin")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ValidNumberedIndexWinsEvenWhenReferencedAndUnreferencedDamageIsReported(bool valid)
    {
        Vpk(At("pak_000.vpk"), 1, "", new Entry("own.bin", 0));
        if (!valid)
        {
            using var file = File.OpenWrite(At("pak_000.vpk"));
            file.SetLength(file.Length - 1);
        }
        Vpk(At("pak_dir.vpk"), 1, "", new Entry("other.bin", 4, Volume: valid ? (ushort)0 : (ushort)1));

        var result = cli.Run("upack", "-i", "pak_000.vpk", "--list", "--json");
        Assert.Equal(valid ? 0 : 1, result.ExitCode);
        var item = Assert.Single(result.Json.GetProperty("items").EnumerateArray());
        Assert.Equal("pak_000.vpk", item.GetProperty("input").GetString());
        if (valid) Assert.Equal("own.bin", item.GetProperty("entries")[0].GetProperty("path").GetString());
        else Assert.NotEmpty(item.GetProperty("diagnostics").EnumerateArray());
    }

    [Theory]
    [InlineData(true, "src/pak_001.vpk/chair.mdl", 1)]
    [InlineData(false, "src/pak_001.vpk/chair.mdl", 1)]
    [InlineData(true, "src/pak_001.vpk.old/chair.mdl", 0)]
    [InlineData(false, "src/pak_001.vpk.old/chair.mdl", 0)]
    public void MissingCompanionCannotBecomeAnOutputDirectory(bool preview, string selected, int exit)
    {
        Directory.CreateDirectory(At("src"));
        Vpk(At("src/pak_dir.vpk"), 1, "ok", new Entry(selected, 2), new Entry("skip.bin", 3, Volume: 1));

        var report = Run(@"src\pak_dir.vpk", exit, preview, output: ".", includes: [selected]);
        var item = Assert.Single(report.GetProperty("items").EnumerateArray());
        Assert.Empty(Paths(item, "dependencies"));
        Assert.False(Directory.Exists(At("src/pak_001.vpk")));
        if (exit == 1)
        {
            var issue = Assert.Single(item.GetProperty("diagnostics").EnumerateArray());
            Assert.Equal("output_error", issue.GetProperty("code").GetString());
            if (preview) Assert.Empty(Paths(item, "plannedOutputs"));
        }
        else if (preview) Assert.Equal(new[] { selected.Replace('/', '\\') }, Paths(item, "plannedOutputs"));
        else Assert.Equal("ok", File.ReadAllText(At(selected)));
    }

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
        public IEnumerable<string> Group(IReadOnlyList<string> files, bool allowIndexFallback, CancellationToken token) => files;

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

        var result = new AssetBatch(At("packs"), At("out")).Run(handler, cancellation.Token);

        Assert.True(result.Cancelled);
        Assert.Equal("cancelled", Assert.Single(result.Diagnostics).Code);
        var interrupted = Assert.Single(result.Items);
        Assert.Equal(1, interrupted.FilesWritten);
        Assert.Equal("partial", interrupted.Status);
        Assert.Equal(130, AssetCommand.Run(["upack", "-i", At("packs"), "-o", At("out")], cancellation.Token));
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

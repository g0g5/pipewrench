using System.Text.Json;

namespace Pipewrench.Tests.Models;

public sealed class DecompileTests : IDisposable
{
    private readonly PipewrenchCli cli = new();

    public void Dispose() => cli.Dispose();

    private string Full(string path) => Path.Combine(cli.Root, path);

    private void Put(string path, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Full(path))!);
        File.WriteAllBytes(Full(path), bytes);
    }

    private string Read(string path) => File.ReadAllText(Full(@"out\" + path));

    private JsonElement Run(int exit, string input = "models", bool preview = false, string output = "out")
    {
        var result = preview
            ? cli.Run("decompile", "--input", input, "--output", output, "--dry-run", "--json")
            : cli.Run("decompile", "-i", input, "-o", output, "--json");
        Assert.Equal(exit, result.ExitCode);
        var report = result.Json;
        Assert.Equal("decompile", report.GetProperty("command").GetString());
        Assert.Equal(preview, report.GetProperty("dryRun").GetBoolean());
        Assert.Equal(Full(input), report.GetProperty("input").GetString());
        Assert.Equal(Full(output), report.GetProperty("output").GetString());

        var items = report.GetProperty("items").EnumerateArray().ToArray();
        var summary = report.GetProperty("summary");
        Assert.Equal(items.Length, summary.GetProperty("total").GetInt32());
        foreach (var status in new[] { preview ? "planned" : "succeeded", "partial", "failed" })
            Assert.Equal(items.Count(i => i.GetProperty("status").GetString() == status),
                summary.GetProperty(status).GetInt32());
        foreach (var field in new[] { "filesWritten", "overwritten" })
        {
            var count = items.Sum(i => i.GetProperty(field).GetInt32());
            Assert.Equal(count, summary.GetProperty(field).GetInt32());
            if (preview) Assert.Equal(0, count);
        }
        return report.GetProperty("items");
    }

    private static void Item(JsonElement item, string input, int version, string status)
    {
        Assert.Equal(input, item.GetProperty("input").GetString());
        Assert.Equal(version, item.GetProperty("version").GetInt32());
        Assert.Equal(status, item.GetProperty("status").GetString());
        if (status is "partial" or "failed") Assert.NotEmpty(Code(item));
    }

    private static string Code(JsonElement item) =>
        item.GetProperty("diagnostics")[0].GetProperty("code").GetString()!;

    private static void Mentions(JsonElement item, string expected) =>
        Assert.Contains(item.GetProperty("diagnostics").EnumerateArray(), diagnostic =>
            diagnostic.EnumerateObject().Any(p => p.Value.ValueKind == JsonValueKind.String &&
                p.Value.GetString()!.Contains(expected, StringComparison.OrdinalIgnoreCase)));

    private void Outputs(params string[] expected)
    {
        var files = Directory.GetFiles(Full("out"), "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(Full("out"), f));
        Assert.Equal(expected.Order(), files.Order());
    }

    private static string GoldenDirectory([System.Runtime.CompilerServices.CallerFilePath] string file = "") =>
        Path.Combine(Path.GetDirectoryName(file)!, "Golden");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ProtectsLaterModelDependenciesBeforeProcessingFirstModel(bool preview)
    {
        var vvd = StudioFile.Vvd();
        Put(@"out\src\a.mdl", StudioFile.Gold("a", @"src\mug.vvd"));
        Put(@"out\src\mug.mdl", StudioFile.Source("mug"));
        Put(@"out\src\mug.vvd", vvd);
        Put(@"out\src\mug.dx90.vtx", StudioFile.Vtx());

        var items = Run(1, @"out\src", preview);
        Assert.Equal(vvd, File.ReadAllBytes(Full(@"out\src\mug.vvd")));
        Assert.Contains(items[0].GetProperty("status").GetString(), new[] { "partial", "failed" });
        Mentions(items[0], "mug.vvd");
        Item(items[1], "mug.mdl", 49, preview ? "planned" : "succeeded");
        if (preview)
        {
            Assert.Empty(items[0].GetProperty("plannedOverwrites").EnumerateArray());
            Assert.DoesNotContain(items[0].GetProperty("plannedOutputs").EnumerateArray(),
                p => string.Equals(p.GetString(), @"src\mug.vvd", StringComparison.OrdinalIgnoreCase));
        }
        else Assert.Contains("ceramic", Read("cup.smd"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(120)]
    public void ExtendedVtxStripsUseBothGroupsRegardlessOfPadding(int padding)
    {
        Put(@"models\mug.mdl", StudioFile.Source("mug"));
        Put(@"models\mug.vvd", StudioFile.Vvd());
        Put(@"models\mug.dx90.vtx", StudioFile.ExtendedVtx(padding));
        Item(Assert.Single(Run(0).EnumerateArray()), "mug.mdl", 49, "succeeded");

        // Both extended strip groups describe the same triangle as the reference model.
        var reference = File.ReadAllText(Path.Combine(GoldenDirectory(), "mug", "cup.smd"));
        var start = reference.IndexOf("triangles", StringComparison.Ordinal);
        var triangle = reference[reference.IndexOf("ceramic", StringComparison.Ordinal)..
            reference.LastIndexOf("end", StringComparison.Ordinal)];
        var actual = Read("cup.smd");
        Assert.Contains("triangles", actual);
        Assert.Equal(reference[start..].Replace("end", triangle + "end"),
            actual[actual.IndexOf("triangles", StringComparison.Ordinal)..]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BrokenVtxDoesNotPublishAnEmptyOrInvalidMesh(bool invalidIndex)
    {
        Put(@"models\mug.mdl", StudioFile.Source("mug"));
        Put(@"models\mug.vvd", StudioFile.Vvd());
        Put(@"models\mug.dx90.vtx", StudioFile.BrokenVtx(invalidIndex));
        Put(@"out\cup.smd", "previous"u8.ToArray());
        Item(Assert.Single(Run(1).EnumerateArray()), "mug.mdl", 49, "partial");
        Assert.Equal("previous", Read("cup.smd"));
        Assert.Contains(@"mug_anims\idle.smd", Read("mug.qc"));
        Assert.Contains("time 0", Read(@"mug_anims\idle.smd"));
    }

    [Fact]
    public void IndependentModelCannotSatisfyGoldSequenceDependency()
    {
        Put(@"models\actor.mdl", StudioFile.Gold("actor", null, separateSequence: true));
        Put(@"models\actorT.mdl", StudioFile.Gold("actorT", "shirt.bmp", textureOnly: true));
        Put(@"models\actor01.mdl", StudioFile.Source("pure", mesh: false, version: 48));
        var items = Run(1);
        Assert.Equal(2, items.GetArrayLength());
        Item(items[0], "actor.mdl", 10, "failed");
        Mentions(items[0], "actor01.mdl");
        Item(items[1], "actor01.mdl", 48, "succeeded");
        Assert.Contains(@"actor01_anims\idle.smd", Read("actor01.qc"));
    }

    [Fact]
    public void GoldTextureNameUsesWindowsAnsiInModelAndUtf8InSmd()
    {
        var encoding = StudioFile.WindowsAnsi;
        var texture = new[] { "木头.bmp", "café.bmp", "дерево.bmp", "©.bmp" }
            .First(name => encoding.GetString(encoding.GetBytes(name)) == name);
        Put(@"models\deskT.mdl", StudioFile.Gold("deskT", texture));
        Item(Assert.Single(Run(0).EnumerateArray()), "deskT.mdl", 10, "succeeded");
        Assert.True(File.Exists(Full(Path.Combine("out", texture))));
        Assert.Contains(texture, Read("body.smd"));
    }

    // Complete outputs from Crowbar 0.74 with fresh settings and these exact binary inputs.
    [Theory]
    [InlineData("actor")]
    [InlineData("deskT")]
    [InlineData("mug")]
    [InlineData("pure")]
    public void MatchesCrowbar074(string name)
    {
        Put(@"models\actor.mdl", StudioFile.Gold("actor", null, separateSequence: true));
        Put(@"models\actorT.mdl", StudioFile.Gold("actorT", "shirt.bmp", textureOnly: true));
        Put(@"models\actor01.mdl", StudioFile.SequenceGroup("actor"));
        Put(@"models\deskT.mdl", StudioFile.Gold("deskT", "wood.bmp"));
        Put(@"models\mug.mdl", StudioFile.Source("mug"));
        Put(@"models\mug.vvd", StudioFile.Vvd());
        Put(@"models\mug.dx90.vtx", StudioFile.Vtx());
        Put(@"models\pure.mdl", StudioFile.Source("pure", mesh: false, version: 48));

        var item = Assert.Single(Run(0, $@"models\{name}.mdl").EnumerateArray());
        var golden = Path.Combine(GoldenDirectory(), name);
        var paths = Directory.GetFiles(golden, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(golden, f)).ToArray();
        Outputs(paths);
        Assert.Equal(paths.Length, item.GetProperty("filesWritten").GetInt32());
        foreach (var path in paths)
        {
            var expected = File.ReadAllBytes(Path.Combine(golden, path));
            var actual = File.ReadAllBytes(Full(@"out\" + path));
            if (Path.GetExtension(path) == ".bmp")
                Assert.Equal(expected, actual);
            else
                Assert.Equal(WithoutCredit(expected), WithoutCredit(actual));
        }

        static string WithoutCredit(byte[] bytes)
        {
            var text = System.Text.Encoding.UTF8.GetString(bytes);
            return text.StartsWith("// Created by ", StringComparison.Ordinal)
                ? text[(text.IndexOf('\n') + 1)..] : text;
        }
    }

    [Fact]
    public void DistinguishesUnsupportedVersionsFromBadMagicAndTruncatedSupportedModels()
    {
        int[] supported = [6, 10, 27, 28, 29, 30, 31, 32, 35, 36, 37, 44, 45, 46, 47, 48, 49,
            52, 53, 54, 55, 56, 58, 59, 2531];
        Put(@"models\a.mdl", StudioFile.Header(57));
        Put(@"models\b.mdl", StudioFile.Header(49, "NOPE"));
        foreach (int version in supported)
            Put($@"models\v{version:D4}.mdl", StudioFile.Header(version));

        var items = Run(1);
        Assert.Equal(2 + supported.Length, items.GetArrayLength());
        Item(items[0], "a.mdl", 57, "failed");
        Assert.Equal("failed", items[1].GetProperty("status").GetString());
        Assert.NotEmpty(Code(items[1]));
        Assert.NotEqual(Code(items[0]), Code(items[1]));
        for (int i = 0; i < supported.Length; i++)
        {
            Item(items[i + 2], $"v{supported[i]:D4}.mdl", supported[i], "failed");
            Assert.NotEqual(Code(items[0]), Code(items[i + 2]));
        }
    }

    [Fact]
    public void GroupsExternalTexturesAndSequenceDataWithoutHidingOtherSuffixes()
    {
        Put(@"models\props\actor.MDL", StudioFile.Gold("actor", null, separateSequence: true));
        Put(@"models\props\actorT.mdl", StudioFile.Gold("actorT", "shirt.bmp", textureOnly: true));
        Put(@"models\props\actor01.mdl", StudioFile.SequenceGroup("actor"));
        Put(@"models\props\actor02.mdl", StudioFile.Gold("actor02", "cap.bmp", "hat"));
        Put(@"models\deskT.mdl", StudioFile.Gold("deskT", "wood.bmp"));
        Put(@"models\readme.txt", [0]);

        foreach (bool preview in new[] { true, false })
        {
            var items = Run(0, preview: preview);
            Assert.Equal(3, items.GetArrayLength());
            var status = preview ? "planned" : "succeeded";
            Item(items[0], "deskT.mdl", 10, status);
            Item(items[1], @"props\actor.MDL", 10, status);
            Item(items[2], @"props\actor02.mdl", 10, status);
            if (preview) Assert.False(Directory.Exists(Full("out")));
        }
        var qc = Read(@"props\actor.qc");
        Assert.Contains("studio \"body\"", qc);
        Assert.Contains(@"actor_anims\idle", qc);
        var anim = Read(@"props\actor_anims\idle.smd");
        Assert.Contains("time 1", anim);
        Assert.Contains("-3.250000", anim);
        Assert.Contains("-1.570796", anim);
        var mesh = Read(@"props\body.smd");
        Assert.Contains("0 \"root\" -1", mesh);
        Assert.Contains("shirt.bmp", mesh);
        Assert.Contains("0.333333 0.333333", mesh);
        var bmp = File.ReadAllBytes(Full(@"out\props\shirt.bmp"));
        Assert.Equal("BM"u8.ToArray(), bmp[..2]);
        Assert.Equal(new byte[] { 25, 100, 150, 0 }, bmp[54..58]);
        Assert.Equal(new byte[] { 12, 13, 14, 15 }, bmp[1078..1082]);
        Assert.True(File.Exists(Full(@"out\wood.bmp")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MixedBatchReportsMissingDependenciesAndKeepsProcessing(bool preview)
    {
        Put(@"models\a.mdl", StudioFile.Gold("a", null));
        Put(@"models\b.mdl", StudioFile.Gold("b", "b.bmp", separateSequence: true));
        Put(@"models\c.mdl", StudioFile.Source("c"));
        Put(@"models\c.dx90.vtx", StudioFile.Vtx());
        Put(@"models\d.mdl", StudioFile.Source("d", mesh: false, ani: true));
        Put(@"models\e.mdl", StudioFile.Source("e", mesh: false, version: 48));
        var items = Run(1, preview: preview);
        Assert.Equal(5, items.GetArrayLength());
        Item(items[0], "a.mdl", 10, "failed");
        Mentions(items[0], "aT.mdl");
        Item(items[1], "b.mdl", 10, "failed");
        Mentions(items[1], "b01.mdl");
        Item(items[2], "c.mdl", 49, "partial");
        Mentions(items[2], "c.vvd");
        Item(items[3], "d.mdl", 49, "partial");
        Mentions(items[3], "d.ani");
        Item(items[4], "e.mdl", 48, preview ? "planned" : "succeeded");
        if (preview) Assert.False(Directory.Exists(Full("out")));
        else
        {
            Assert.Contains("$modelname", Read("c.qc"));
            Assert.Contains("$modelname", Read("d.qc"));
            Assert.Contains(@"e_anims\idle.smd", Read("e.qc"));
            Assert.Contains("time 0", Read(@"e_anims\idle.smd"));
            Assert.False(File.Exists(Full(@"out\cup.smd")));
        }
    }

    [Fact]
    public void FirstMatchingVtxDrivesLodsAndResolvedQcReferences()
    {
        Put(@"models\props\mug.mdl", StudioFile.Source("mug"));
        Put(@"models\props\mug.vvd", StudioFile.Vvd());
        Put(@"models\props\mug.dx11.vtx", StudioFile.Vtx(matching: false, lods: 1));
        Put(@"models\props\mug.dx90.vtx", StudioFile.Vtx());
        Put(@"models\props\mug.dx80.vtx", StudioFile.Vtx(lods: 1));
        var item = Assert.Single(Run(0, @"models\props\mug.mdl").EnumerateArray());
        Item(item, "mug.mdl", 49, "succeeded");
        Assert.Equal(4, item.GetProperty("filesWritten").GetInt32());
        Outputs("mug.qc", "cup.smd", "cup_lod1.smd", @"mug_anims\idle.smd");
        var qc = Read("mug.qc");
        Assert.Contains("$definebone \"root\"", qc);
        Assert.Contains("$lod 15", qc);
        Assert.Contains(@"mug_anims\idle.smd", qc);
        foreach (var path in new[] { "cup.smd", "cup_lod1.smd" })
        {
            Assert.Contains(path, qc);
            var smd = Read(path);
            Assert.Contains("triangles", smd);
            Assert.Contains("ceramic", smd);
            Assert.DoesNotContain("props/", smd);
            Assert.Contains("1.250000", smd);
            Assert.Contains("0.125000 0.625000", smd);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MismatchedMeshDataNeverReplacesPreviousMesh(bool badVvd)
    {
        Put(@"models\a.mdl", StudioFile.Source("a"));
        Put(@"models\a.vvd", StudioFile.Vvd(matching: !badVvd));
        Put(@"models\a.dx11.vtx", StudioFile.Vtx(matching: badVvd));
        Put(@"out\cup.smd", "previous"u8.ToArray());
        var item = Assert.Single(Run(1).EnumerateArray());
        Item(item, "a.mdl", 49, "partial");
        Mentions(item, badVvd ? ".vvd" : ".vtx");
        Assert.Equal("previous", Read("cup.smd"));
        Assert.Contains("time 0", Read(@"a_anims\idle.smd"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PriorModelOwnsCaseInsensitiveTargetAndLaterModelIsSkippedAsAWhole(bool sharedMesh)
    {
        Put(@"models\props\a.mdl", StudioFile.Gold("a", "skin.bmp"));
        Put(@"models\props\B.mdl", StudioFile.Gold("B", sharedMesh ? "new.bmp" : "SKIN.bmp",
            sharedMesh ? "BODY" : "other", red: 255));
        Put(@"models\props\c.mdl", StudioFile.Gold("c", "last.bmp", "end"));
        Put(@"out\props\B.qc", "old"u8.ToArray());
        var items = Run(1);
        Item(items[0], @"props\a.mdl", 10, "succeeded");
        Item(items[1], @"props\B.mdl", 10, "failed");
        Item(items[2], @"props\c.mdl", 10, "succeeded");
        Assert.Equal(0, items[1].GetProperty("filesWritten").GetInt32());
        var conflict = Assert.Single(items[1].GetProperty("diagnostics").EnumerateArray(),
            d => d.GetProperty("code").GetString() == "model_output_conflict");
        Assert.Equal(@"props\a.mdl", conflict.GetProperty("previousInput").GetString());
        Assert.Equal(sharedMesh ? @"props\body.smd" : @"props\skin.bmp",
            conflict.GetProperty("path").GetString(), ignoreCase: true);
        Assert.Equal("old", Read(@"props\B.qc"));
        Assert.Contains("skin.bmp", Read(@"props\body.smd"));
        Assert.Equal(150, File.ReadAllBytes(Full(@"out\props\skin.bmp"))[56]);
        Outputs(@"props\a.qc", @"props\B.qc", @"props\c.qc", @"props\body.smd", @"props\end.smd",
            @"props\skin.bmp", @"props\last.bmp", @"props\a_anims\idle.smd", @"props\c_anims\idle.smd");
    }

    [Fact]
    public void RepeatedRunExcludesNestedOutputAndCountsActualReplacements()
    {
        const string output = @"models\source";
        Put(@"models\a.mdl", StudioFile.Gold("a", "skin.bmp"));
        Put(output + @"\junk.mdl", [1]);
        Put(output + @"\a.qc", "old"u8.ToArray());
        var item = Assert.Single(Run(0, preview: true, output: output).EnumerateArray());
        Item(item, "a.mdl", 10, "planned");
        Assert.Contains("a.qc", item.GetProperty("plannedOutputs").EnumerateArray().Select(p => p.GetString()));
        Assert.Equal("a.qc", Assert.Single(item.GetProperty("plannedOverwrites").EnumerateArray()).GetString());
        Assert.Equal("old", File.ReadAllText(Full(output + @"\a.qc")));
        Assert.Equal(2, Directory.GetFiles(Full(output), "*", SearchOption.AllDirectories).Length);
        foreach (int count in new[] { 1, 4 })
        {
            item = Assert.Single(Run(0, output: output).EnumerateArray());
            Assert.Equal(4, item.GetProperty("filesWritten").GetInt32());
            Assert.Equal(count, item.GetProperty("overwritten").GetInt32());
        }
        Assert.Equal(new byte[] { 1 }, File.ReadAllBytes(Full(output + @"\junk.mdl")));
    }

    [Fact]
    public void EmbeddedTextureCannotEscapeOutputOrReplaceAnInput()
    {
        var source = StudioFile.Gold("a", @"..\models\a.mdl");
        Put(@"models\a.mdl", source);
        Put(@"models\b.mdl", StudioFile.Gold("b", @"..\outside.bmp", "other"));
        Put("outside.bmp", [1]);
        var items = Run(1);
        Assert.Equal(2, items.GetArrayLength());
        Assert.All(items.EnumerateArray(), item =>
        {
            Assert.Contains(item.GetProperty("status").GetString(), new[] { "partial", "failed" });
            Assert.NotEmpty(Code(item));
        });
        Assert.Equal(source, File.ReadAllBytes(Full(@"models\a.mdl")));
        Assert.Equal(new byte[] { 1 }, File.ReadAllBytes(Full("outside.bmp")));
    }

    [Theory]
    [InlineData("models")]
    [InlineData(@"models\a.mdl")]
    public void RejectsInPlaceOutputBeforeCreatingFiles(string input)
    {
        Put(@"models\a.mdl", StudioFile.Gold("a", "skin.bmp"));
        var result = cli.Run("decompile", "-i", input, "-o", "models");
        Assert.Equal(2, result.ExitCode);
        Assert.Single(Directory.GetFileSystemEntries(Full("models")));
    }

    [Fact]
    public void LockedTargetSurvivesFailedReplacementWithNoStagingFiles()
    {
        Put(@"models\a.mdl", StudioFile.Gold("a", "skin.bmp"));
        Put(@"out\skin.bmp", "old"u8.ToArray());
        using var locked = File.Open(Full(@"out\skin.bmp"), FileMode.Open, FileAccess.Read, FileShare.Read);
        var item = Assert.Single(Run(1).EnumerateArray());
        Item(item, "a.mdl", 10, "partial");
        Mentions(item, "skin.bmp");
        Assert.Equal("old", Read("skin.bmp"));
        Outputs("skin.bmp", "body.smd", "a.qc", @"a_anims\idle.smd");
    }
}

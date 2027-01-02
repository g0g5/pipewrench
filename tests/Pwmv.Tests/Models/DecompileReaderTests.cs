namespace Pwmv.Tests.Models;

public sealed class DecompileReaderTests
{
    // Exercise the enriched stream fixtures independently through the disk CLI.
    [Theory]
    [InlineData(6, false)]
    [InlineData(10, false)]
    [InlineData(44, false)]
    [InlineData(45, false)]
    [InlineData(46, false)]
    [InlineData(47, false)]
    [InlineData(48, false)]
    [InlineData(48, true)]
    [InlineData(48, false, true)]
    [InlineData(49, false)]
    [InlineData(54, false)]
    [InlineData(55, false)]
    [InlineData(56, false)]
    [InlineData(58, false)]
    [InlineData(59, false)]
    public void OriginalFixturesProduceMeshAndAnimation(int version, bool external, bool sections = false)
    {
        using var cli = new PipewrenchCli();
        void Put(string name, byte[] bytes) => File.WriteAllBytes(Path.Combine(cli.Root, name), bytes);
        var name = version switch { 6 => "early", 10 => "guard", _ => "mug" };
        if (version == 6) Put("early.mdl", ModelFixtures.Gold6());
        else if (version == 10)
        {
            Put("guard.mdl", ModelFixtures.Gold());
            Put("guard01.mdl", StudioFile.SequenceGroup("guard"));
            Put("guardT.mdl", StudioFile.Gold("guardT", "skin.bmp", textureOnly: true));
        }
        else
        {
            Put("mug.mdl", sections ? ModelFixtures.SectionedSource() : ModelFixtures.Source(version, external));
            Put("mug.vvd", ModelFixtures.Vvd(version));
            Put("mug.dx90.vtx", ModelFixtures.Vtx());
            if (external) Put("mug.ani", ModelFixtures.Ani());
        }
        var run = cli.Run("decompile", "-i", name + ".mdl", "-o", "out", "--json");
        Assert.True(run.ExitCode == 0, run.Stdout + run.Stderr);
        var smds = Directory.GetFiles(Path.Combine(cli.Root, "out"), "*.smd", SearchOption.AllDirectories)
            .Select(File.ReadAllText).ToArray();
        Assert.Contains(smds, s => s.Contains("triangles"));
        var animation = Assert.Single(smds, s => !s.Contains("triangles"));
        Assert.Contains(version == 6 ? "time 0" : sections ? "time 2" : "time 1", animation);
        // The SMD writer rotates root X to -Y. Check the actual sample, not just a frame marker.
        if (version == 10) Assert.Contains("-3.250000", animation);
        if (version >= 44) Assert.Contains(sections ? "-4.000000" : "-3.000000", animation);
    }

    [Theory]
    [InlineData(4, true)]  // Only the version is readable.
    [InlineData(19, true)] // Final checksum byte missing.
    [InlineData(20, false)] // A matching checksum commits decompile to this file.
    [InlineData(36, false)] // Complete header, missing body.
    public void TruncatedDx11FallsThroughToValidDx90OnlyBeforeChecksum(int length, bool fallback)
    {
        using var cli = new PipewrenchCli();
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.mdl"), ModelFixtures.Source());
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.vvd"), ModelFixtures.Vvd());
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.dx11.vtx"), ModelFixtures.Vtx()[..length]);
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.dx90.vtx"), ModelFixtures.Vtx());

        var run = cli.Run("decompile", "-i", "mug.mdl", "-o", "out", "--json");
        var item = Assert.Single(run.Json.GetProperty("items").EnumerateArray());
        if (!fallback)
        {
            Assert.Equal(1, run.ExitCode);
            Assert.Equal("partial", item.GetProperty("status").GetString());
            Assert.Contains(item.GetProperty("diagnostics").EnumerateArray(),
                d => d.GetProperty("path").GetString() == "mug.dx11.vtx");
            Assert.False(File.Exists(Path.Combine(cli.Root, "out", "cup.smd")));
            return;
        }

        Assert.True(run.ExitCode == 0, run.Stdout + run.Stderr);
        Assert.Equal("succeeded", item.GetProperty("status").GetString());
        Assert.Equal(4, item.GetProperty("filesWritten").GetInt32());
        Assert.Empty(item.GetProperty("diagnostics").EnumerateArray());
        Assert.Equal(new[] { "mug.dx90.vtx", "mug.vvd" },
            item.GetProperty("dependencies").EnumerateArray().Select(d => d.GetString()).Order());
        foreach (var mesh in new[] { "cup.smd", "cup_lod1.smd" })
            Assert.Contains("triangles", File.ReadAllText(Path.Combine(cli.Root, "out", mesh)));
    }

    // In StudioFile.Vtx() LOD 0 has one group at 101 with three indices.
    // Its only strip must address [0,3). Keep the individual indices valid.
    internal static byte[] OverrunningStrip()
    {
        var vtx = StudioFile.Vtx();
        vtx[101 + 58 + 4] = 1; // indexMeshIndex -> [1,4)
        return vtx;
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void StripRangeIsCheckedBeforePublishingMesh(bool corrupt, bool dryRun)
    {
        using var cli = new PipewrenchCli();
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.mdl"), StudioFile.Source("mug"));
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.vvd"), StudioFile.Vvd());
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.dx90.vtx"), corrupt ? OverrunningStrip() : StudioFile.Vtx());
        var output = Directory.CreateDirectory(Path.Combine(cli.Root, "out"));
        var mesh = Path.Combine(output.FullName, "cup.smd");
        File.WriteAllText(mesh, "previous");

        string[] args = ["decompile", "-i", "mug.mdl", "-o", "out", "--json"];
        var result = cli.Run(dryRun ? [.. args, "--dry-run"] : args);
        var item = Assert.Single(result.Json.GetProperty("items").EnumerateArray());
        Assert.Equal(corrupt ? "partial" : dryRun ? "planned" : "succeeded", item.GetProperty("status").GetString());
        Assert.Equal(corrupt ? 1 : 0, result.ExitCode);
        if (corrupt || dryRun) Assert.Equal("previous", File.ReadAllText(mesh));
        else Assert.Contains("ceramic", File.ReadAllText(mesh));
        if (corrupt && dryRun)
            Assert.DoesNotContain(item.GetProperty("plannedOutputs").EnumerateArray(), p => p.GetString() == "cup.smd");
        if (!dryRun) Assert.Contains("time 0", File.ReadAllText(Path.Combine(output.FullName, "mug_anims", "idle.smd")));
    }
}

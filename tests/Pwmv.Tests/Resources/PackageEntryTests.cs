using System.Reflection;
using System.Text;
using Pipewrench.Assets;
using static Pipewrench.Testing.Packages;

namespace Pwmv.Tests.Resources;

public sealed class PackageEntryTests : IDisposable
{
    private readonly PipewrenchCli files = new();
    public void Dispose() => files.Dispose();
    private string At(string path) => Path.Combine(files.Root, path);

    private delegate void CopyEntry(PackageArchive archive, PackageEntry entry, Stream directory,
        Stream data, Stream output, long maxDecodedBytes, CancellationToken token);

    private void Copy(string file, string name, Stream output, long limit, CancellationToken token = default)
    {
        using var reader = new PackageReader(File.OpenRead(At(file)), default);
        var archive = reader.ReadDirectory(At(file));
        var entry = Assert.Single(archive.Entries, e => e.Name.Replace('\\', '/') == name);
        using var volume = entry.Volume == null ? null : File.OpenRead(entry.Volume);
        var method = typeof(PackageArchive).GetMethod("CopyEntry",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
            [typeof(PackageEntry), typeof(Stream), typeof(Stream), typeof(Stream), typeof(long), typeof(CancellationToken)])
            ?? throw new MissingMethodException(typeof(PackageArchive).FullName, "CopyEntry");
        var copy = method.CreateDelegate<CopyEntry>();
        copy(archive, entry, reader.BaseStream, volume ?? reader.BaseStream, output, limit, token);
        Assert.True(reader.BaseStream.CanRead && (volume?.CanRead ?? true) && output.CanWrite);
    }

    private void Check(string file, string name, string expected)
    {
        using var output = new MemoryStream();
        var bytes = Encoding.ASCII.GetBytes(expected);
        Copy(file, name, output, bytes.Length);
        Assert.Equal(bytes, output.ToArray());
        if (bytes.Length == 0) return;

        using var shortOutput = new MemoryStream();
        Assert.Throws<InvalidDataException>(() => Copy(file, name, shortOutput, bytes.Length - 1));
        Assert.True(shortOutput.Length < bytes.Length);
    }

    [Theory]
    [InlineData("game_dir.vpk", "game_002.vpk", 1)]
    [InlineData("game_dir.vpk", "game_002.vpk", 2)]
    [InlineData("game_fdr.fpx", "game_002.fpx", 1)]
    public void PreloadAndDataUseDistinctStreamsAndExactDecodedBudget(string index, string part, int version)
    {
        File.WriteAllText(At(part), "xbodyy");
        Vpk(At(index), version, "xtex",
            new Entry("models/a.mdl", 4, 1, 2, "IDST"),
            new Entry("materials/b.vtf", 3, 1, Preload: "!"),
            new Entry("models/pre.mdl", 0, Volume: 8, Preload: "only"),
            new Entry("models/empty.mdl", 0),
            new Entry("models/missing.mdl", 5, Volume: 9));
        Check(index, "models/a.mdl", "IDSTbody");
        Check(index, "materials/b.vtf", "!tex");
        Check(index, "models/pre.mdl", "only");
        Check(index, "models/empty.mdl", "");
    }

    [Fact]
    public void GmaGeneratedMetadataAndStoredContentBothCountAgainstTheLimit()
    {
        Gma(At("addon.gma"), "Patch", "models/a.mdl");
        Check("addon.gma", "addon.json", "{\r\n\"title\":\"Patch\",\r\n\"type\":\"map\"\r\n}");
        Check("addon.gma", "models/a.mdl", "Patch");
    }

    [Fact]
    public void ApkBodyCannotBorrowFromHeaderOrDirectory()
    {
        Apk(At("map.apk"), ("a", "x"), ("b", "ok"), ("c", "z"));
        using (var writer = new BinaryWriter(File.OpenWrite(At("map.apk"))))
        {
            const int directory = 16 + 4, descriptorSize = 4 + 2 + 16;
            writer.BaseStream.Position = directory + 6;
            writer.Write(15);
            writer.BaseStream.Position = directory + 2 * descriptorSize + 6;
            writer.Write(directory);
        }

        Assert.Throws<InvalidDataException>(() => Copy("map.apk", "a", Stream.Null, 100));
        Assert.Throws<InvalidDataException>(() => Copy("map.apk", "c", Stream.Null, 100));
        Check("map.apk", "b", "ok");
    }

    [Fact]
    public void VpkV2TrailingSectionsCannotSupplyMissingEmbeddedBytes()
    {
        Vpk(At("bad.vpk"), 2, "abc", new Entry("a.txt", 4));
        using (var tail = File.Open(At("bad.vpk"), FileMode.Append))
            tail.Write("trailing data"u8);
        Assert.Throws<InvalidDataException>(() => Copy("bad.vpk", "a.txt", Stream.Null, 4));
    }

    [Fact]
    public void BloodlinesBodyUsesItsOwnOffsetBeforeTheFooterDirectory()
    {
        Vtmb(At("pack.vpk"));
        Check("pack.vpk", "maps/night.bsp", "blood");
    }

    [Fact]
    public void Alpha8CountsDecodedBytesAcrossPreloadRawAndCompressedBlocksBeforeWriting()
    {
        // Original synthetic Alpha8 vector from UpackTests.TitanfallDecodesCrowbarAlpha8BlockAfterPreloadAndRawBlock.
        var block = Convert.FromBase64String("UAABAUFBpcGV3cmVuY29oIEFscAbAb3BCFKHNCGjfv63/v7xgH7+gH654wDAaR8/Lg==");
        var text = string.Concat(Enumerable.Repeat("Pipewrench Alpha8!\n", 128));
        Titanfall(files.Root, block, text.Length);
        using var output = new MemoryStream();
        const string file = "englishclient_map_dir.vpk";
        Assert.Throws<InvalidDataException>(() => Copy(file, "blocks.bin", output, text.Length + 2));
        Assert.Equal(0, output.Length);
        Check(file, "blocks.bin", "!CD" + text);
    }

    [Fact]
    public void UndecodableBlockIsAnErrorEvenWhenWithinBudget()
    {
        Titanfall(files.Root, "AB"u8.ToArray(), 50);
        Assert.Throws<InvalidDataException>(() => Copy("englishclient_map_dir.vpk", "blocks.bin", Stream.Null, 53));
    }

    [Fact]
    public void CancelledReadWritesNothingEvenForPreloadOnly()
    {
        Vpk(At("pre.vpk"), 1, "", new Entry("a.txt", 0, Preload: "header"));
        using var output = new MemoryStream();
        Assert.ThrowsAny<OperationCanceledException>(() => Copy("pre.vpk", "a.txt", output, 6, new(true)));
        Assert.Equal(0, output.Length);
    }
}

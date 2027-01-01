using System.Text;

namespace Pipewrench.Assets;

// Port of Crowbar 0.74 Core/GamePackage. Parse the directory before opening
// volumes: directory order matters, and missing volumes are reported once.
internal sealed class PackageHandler : IAssetHandler
{
    public bool Supports(string extension) => extension.ToLowerInvariant() is ".vpk" or ".fpx" or ".gma" or ".apk";

    public IEnumerable<string> Group(IReadOnlyList<string> files) => Group(files, false, CancellationToken.None);

    public IEnumerable<string> Group(IReadOnlyList<string> files, bool allowIndexFallback, CancellationToken token)
    {
        var references = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in files)
        {
            token.ThrowIfCancellationRequested();
            string source = file;
            try
            {
                if (Path.GetExtension(file).ToLowerInvariant() is ".vpk" or ".fpx")
                    source = Vpk.DirectoryFile(file, allowIndexFallback, token, IsReferenced);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                // Keep inaccessible candidates so Process can report the failure.
            }
            yield return source;
        }

        bool IsReferenced(string directory, string file)
        {
            if (!references.TryGetValue(directory, out var volumes))
                references[directory] = volumes = ReadVolumes(directory, token);
            return volumes.Contains(file);
        }
    }

    public IEnumerable<string> CompanionCandidates(string source) =>
        Path.GetExtension(source).ToLowerInvariant() is ".vpk" or ".fpx"
            ? ReadVolumes(source, CancellationToken.None) : [];

    private static HashSet<string> ReadVolumes(string source, CancellationToken token)
    {
        try
        {
            using var reader = new PackageReader(File.OpenRead(source), token);
            // Keep only volume names, including missing volumes. Otherwise a
            // preceding package could supply new input for a later one.
            return Vpk.Read(reader, source).Entries.Select(entry => entry.Volume)
                .OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            // Process reports an invalid directory against its own package.
            return [];
        }
    }

    public void Process(AssetTask task)
    {
        task.Format = Path.GetExtension(task.Source)[1..].ToLowerInvariant();
        using var reader = new PackageReader(File.OpenRead(task.Source), task.Token);
        var archive = task.Format switch
        {
            "apk" => ReadApk(reader),
            "gma" => ReadGma(reader),
            _ => Vpk.Read(reader, task.Source)
        };
        if (task.ListOnly)
            task.Entries = archive.ListEntries(task.Token);
        else
            archive.Extract(task, reader.BaseStream);
    }

    private static PackageArchive ReadApk(PackageReader reader)
    {
        if (reader.ReadUInt32() != 0x2357)
            throw new InvalidDataException("Expected a Fairy Tale Busters APK.");
        long dataStart = reader.ReadUInt32();
        uint count = reader.ReadUInt32();
        long directory = reader.ReadUInt32();
        if (dataStart < 16 || directory < dataStart || directory > reader.BaseStream.Length)
            throw new InvalidDataException("Invalid APK directory offset.");

        var archive = new PackageArchive(directory, dataStart);
        reader.BaseStream.Position = directory;
        for (uint i = 0; i < count; i++)
        {
            reader.ReadUInt32(); // name size
            string name = reader.ReadName();
            long offset = reader.ReadUInt32();
            long size = reader.ReadUInt32();
            reader.ReadUInt64(); // next entry offset and reserved field
            archive.Entries.Add(new(name, [new(offset, size)]));
        }
        return archive;
    }

    private static PackageArchive ReadGma(PackageReader reader)
    {
        if (reader.ReadUInt32() != 0x44414D47) // GMAD
            throw new InvalidDataException("Invalid GMA signature.");
        byte version = reader.ReadByte();
        reader.ReadUInt64(); // Steam ID
        reader.ReadUInt64(); // timestamp
        if (version > 1)
            reader.ReadText(); // required content
        string title = reader.ReadText();
        string description = reader.ReadText();
        reader.ReadText(); // author
        reader.ReadUInt32(); // addon version

        var archive = new PackageArchive(reader.BaseStream.Length);
        archive.Entries.Add(new("addon.json", [], Generate: output =>
        {
            // Preserve GmaFile.GetAddonJsonText's literal substitutions and encoding.
            string json = description.Replace("\"description\":", "\"title\":")
                .Replace("\"Description\",", $"\"{title}\",").Trim().Replace("\n", "\r\n");
            output.Write(Encoding.ASCII.GetBytes(json));
        }));
        List<(string Name, long Size)> directory = [];
        while (reader.ReadUInt32() != 0)
        {
            string name = reader.ReadName();
            long size = reader.ReadInt64();
            if (size < 0)
                throw new InvalidDataException($"Invalid GMA size for {name}.");
            reader.ReadUInt32(); // CRC
            directory.Add((name, size));
        }
        long offset = reader.BaseStream.Position;
        foreach (var (name, size) in directory)
        {
            archive.Entries.Add(new(name, [new(offset, size)]));
            offset = checked(offset + size);
        }
        return archive;
    }
}

internal sealed class PackageReader(FileStream input, CancellationToken token)
    : BinaryReader(input)
{
    // Crowbar uses .NET Framework Encoding.Default (the Windows ANSI code page).
    internal static readonly Encoding PackageEncoding = CodePagesEncodingProvider.Instance.GetEncoding(0)!;
    private readonly MemoryStream text = new();
    public long Limit { get; set; } = input.Length;

    public string ReadName() => ReadText(32767);

    public string ReadText(int maxBytes = int.MaxValue)
    {
        token.ThrowIfCancellationRequested();
        text.SetLength(0);
        while (BaseStream.Position < Limit && text.Length <= maxBytes)
        {
            byte value = ReadByte();
            if (value == 0)
                return PackageEncoding.GetString(text.GetBuffer(), 0, (int)text.Length);
            text.WriteByte(value);
            if ((text.Length & 65535) == 0)
                token.ThrowIfCancellationRequested();
        }
        throw new InvalidDataException("Invalid or unterminated package string.");
    }
}

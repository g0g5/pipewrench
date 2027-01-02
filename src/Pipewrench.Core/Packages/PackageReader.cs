using System.Text;

namespace Pipewrench.Assets;

// Directory readers adapted from Crowbar 0.74 Core/GamePackage.
internal sealed class PackageReader(FileStream input, CancellationToken token)
    : BinaryReader(input)
{
    // Crowbar uses .NET Framework Encoding.Default (the Windows ANSI code page).
    internal static readonly Encoding PackageEncoding = CodePagesEncodingProvider.Instance.GetEncoding(0)!;
    private readonly MemoryStream text = new();
    public long Limit { get; set; } = input.Length;

    internal void CheckCancellation() => token.ThrowIfCancellationRequested();

    public static bool Supports(string extension) =>
        extension.ToLowerInvariant() is ".vpk" or ".fpx" or ".gma" or ".apk";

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

    public PackageArchive ReadDirectory(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".apk" => ReadApk(this),
        ".gma" => ReadGma(this),
        _ => Vpk.Read(this, path)
    };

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
        // Required content is a list of zero-terminated strings followed by an empty string.
        if (version > 1)
            while (reader.ReadText().Length != 0) { }
        string title = reader.ReadText();
        string description = reader.ReadText();
        reader.ReadText(); // author
        reader.ReadUInt32(); // addon version

        var archive = new PackageArchive(reader.BaseStream.Length);
        archive.Entries.Add(new("addon.json", [], Generate: limit =>
        {
            // Preserve GmaFile.GetAddonJsonText's literal substitutions and encoding.
            const string placeholder = "\"Description\",";
            string json = description.Replace("\"description\":", "\"title\":").Trim();
            string replacement = $"\"{title}\",";
            long count = json.AsSpan().Count(placeholder);
            long length = (long)json.Length + json.AsSpan().Count('\n') +
                count * ((long)replacement.Length + replacement.AsSpan().Count('\n') - placeholder.Length);
            if (length > limit || length > Array.MaxLength)
                throw new InvalidDataException("Generated addon.json exceeds the size limit.");
            return Encoding.ASCII.GetBytes(json.Replace(placeholder, replacement).Replace("\n", "\r\n"));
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
            reader.CheckCancellation();
            archive.Entries.Add(new(name, [new(offset, size)]));
            offset = checked(offset + size);
        }
        return archive;
    }
}

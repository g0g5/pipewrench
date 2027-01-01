namespace Pipewrench.Assets;

internal static class Vpk
{
    private const uint Valve = 0x55AA1234;
    private const uint Fpx = 0x33FF4132;
    private const uint Titanfall = 196610;
    private const ushort Embedded = 0x7FFF;

    public static string DirectoryFile(string file, bool allowIndexFallback, CancellationToken token,
        Func<string, string, bool> isReferenced)
    {
        string stem = Path.GetFileNameWithoutExtension(file);
        int split = stem.LastIndexOf('_');
        if (split < 0 || stem.Length - split < 4 || stem.AsSpan(split + 1).ContainsAnyExceptInRange('0', '9'))
            return file;

        bool fpx = Path.GetExtension(file).Equals(".fpx", StringComparison.OrdinalIgnoreCase);
        string folder = Path.GetDirectoryName(file)!;
        string name = stem[..split] + (fpx ? "_fdr.fpx" : "_dir.vpk");
        string directory = Path.Combine(folder, name);
        // Titanfall prefixes localized directory files, but not data volumes.
        if (!fpx && name.StartsWith("client", StringComparison.OrdinalIgnoreCase) && !File.Exists(directory))
            directory = Directory.EnumerateFiles(folder, "*" + name)
                .Order(StringComparer.OrdinalIgnoreCase).FirstOrDefault() ?? directory;

        try
        {
            using var reader = new PackageReader(File.OpenRead(file), token);
            if (reader.BaseStream.Length < 4 || reader.ReadUInt32() is not (Valve or Fpx))
                return !fpx && BloodlinesDirectory(reader) != null ? file : directory;

            // Raw volume data may start with a signature. A valid index still wins.
            if (!File.Exists(directory)) return file;
            reader.BaseStream.Position = 0;
            Read(reader, file);
            return file;
        }
        catch (Exception ex) when (ex is InvalidDataException or EndOfStreamException ||
                                   (allowIndexFallback && ex is IOException or UnauthorizedAccessException))
        {
            // Keep unreferenced files so Process reports the original error.
            return isReferenced(directory, file) ? directory : file;
        }
    }

    public static PackageArchive Read(PackageReader reader, string file)
    {
        bool fpx = Path.GetExtension(file).Equals(".fpx", StringComparison.OrdinalIgnoreCase);
        if (reader.ReadUInt32() != (fpx ? Fpx : Valve))
        {
            if (!fpx && BloodlinesDirectory(reader) is { } bloodlines)
                return bloodlines;
            throw new InvalidDataException(fpx ? "Invalid FPX signature." : "Invalid VPK header.");
        }

        uint version = reader.ReadUInt32();
        long treeSize = reader.ReadUInt32();
        long dataEnd = reader.BaseStream.Length;
        switch (version)
        {
            case 1:
                break;
            case 2:
                // The three hash/signature sections after the data must never
                // make a truncated embedded file appear complete.
                dataEnd = Math.Min(dataEnd, 28 + treeSize + reader.ReadUInt32());
                reader.ReadUInt32();
                reader.ReadUInt32();
                reader.ReadUInt32();
                break;
            case Titanfall:
                reader.ReadUInt32();
                break;
            default:
                throw new InvalidDataException($"Unsupported package version {version}.");
        }

        long dataStart = reader.BaseStream.Position + treeSize;
        if (dataStart > reader.BaseStream.Length)
            throw new InvalidDataException("Truncated VPK directory.");
        reader.Limit = dataStart;
        var archive = new PackageArchive(dataEnd, dataStart);
        string prefix = Path.GetFileNameWithoutExtension(file);
        if (prefix.EndsWith(fpx ? "_fdr" : "_dir", StringComparison.OrdinalIgnoreCase))
            prefix = prefix[..^4];
        int client = prefix.IndexOf("client", StringComparison.OrdinalIgnoreCase);
        if (version == Titanfall && client >= 0)
            prefix = prefix[client..];
        var volumes = new Dictionary<ushort, string>();

        while (reader.ReadName() is { Length: > 0 } extension)
        {
            while (reader.ReadName() is { Length: > 0 } folder)
            {
                while (reader.ReadName() is { Length: > 0 } stem)
                {
                    string name = folder == " " ? stem : Path.Combine(folder, stem);
                    if (extension != " ")
                        name += "." + extension;
                    archive.Entries.Add(ReadEntry(name));
                }
            }
        }
        return archive;

        PackageEntry ReadEntry(string name)
        {
            reader.ReadUInt32(); // CRC
            ushort preload = reader.ReadUInt16();
            ushort index = reader.ReadUInt16();
            List<PackageBlock> blocks = [];
            if (version == Titanfall)
            {
                do
                {
                    reader.CheckCancellation();
                    if (reader.BaseStream.Position > reader.Limit - 32)
                        throw new InvalidDataException("Truncated Titanfall block descriptor.");
                    reader.ReadUInt32(); // entry flags
                    reader.ReadUInt16(); // texture flags
                    var block = new PackageBlock(reader.ReadInt64(), reader.ReadInt64(), reader.ReadInt64());
                    if (block.Stored != 0 || block.Decoded != 0)
                        blocks.Add(block);
                } while (reader.ReadUInt16() != ushort.MaxValue);
            }
            else
            {
                long offset = reader.ReadUInt32();
                long length = reader.ReadUInt32();
                if (reader.ReadUInt16() != ushort.MaxValue)
                    throw new InvalidDataException($"Invalid VPK entry terminator for {name}.");
                if (length != 0)
                    blocks.Add(new(index == Embedded ? dataStart + offset : offset, length));
            }

            long preloadOffset = reader.BaseStream.Position;
            reader.BaseStream.Position += preload;
            string? volume = null;
            if (index != Embedded && blocks.Count > 0 && !volumes.TryGetValue(index, out volume))
            {
                volume = Path.Combine(Path.GetDirectoryName(file)!, $"{prefix}_{index:000}{Path.GetExtension(file)}");
                volumes.Add(index, volume);
            }
            return new(name, blocks, volume, preloadOffset, preload);
        }
    }

    // Bloodlines type 0 has no signature. Its directory must end exactly at
    // the nine-byte footer. Type 1 is only an index, not an extractable package.
    private static PackageArchive? BloodlinesDirectory(PackageReader reader)
    {
        var stream = reader.BaseStream;
        long end = stream.Length - 9;
        if (end < 0)
            return null;
        stream.Position = end;
        uint count = reader.ReadUInt32();
        long directory = reader.ReadUInt32();
        if (reader.ReadByte() != 0 || count == 0 || count > (end - directory) / 12)
            return null;

        var archive = new PackageArchive(directory);
        stream.Position = directory;
        for (uint i = 0; i < count; i++)
        {
            reader.CheckCancellation();
            if (stream.Position > end - 12)
                return null;
            uint length = reader.ReadUInt32();
            if (length > 260 || stream.Position + length + 8 > end)
                return null;
            string name = PackageReader.PackageEncoding.GetString(reader.ReadBytes((int)length));
            archive.Entries.Add(new(name, [new(reader.ReadUInt32(), reader.ReadUInt32())]));
        }
        return stream.Position == end ? archive : null;
    }
}

namespace Pipewrench.Assets;

internal readonly record struct PackageBlock(long Offset, long Stored, long Decoded)
{
    public PackageBlock(long offset, long size) : this(offset, size, size) { }

    public bool Fits(long start, long end) =>
        Offset >= start && Stored >= 0 && Stored <= end - Offset &&
        (Stored == Decoded || Stored > 0 && Stored <= Array.MaxLength && Decoded > 0 && Decoded <= Array.MaxLength);
}

internal sealed record PackageEntry(string Name, List<PackageBlock> Blocks, string? Volume = null,
    long PreloadOffset = 0, int PreloadSize = 0, Action<Stream>? Generate = null);

internal sealed class PackageArchive(long dataEnd, long dataStart = 0)
{
    public List<PackageEntry> Entries { get; } = [];

    public ListedEntry[] ListEntries(CancellationToken token)
    {
        var result = new ListedEntry[Entries.Count];
        int i = 0;
        foreach (var entry in Entries)
        {
            token.ThrowIfCancellationRequested();
            result[i++] = new(entry.Name.Replace('\\', '/'), entry.Generate == null ? "stored" : "generated");
        }
        return result;
    }

    public void Extract(AssetTask task, Stream directory)
    {
        task.Selection?.Filter(Entries, task.Token);
        if (Entries.Count == 0) return;

        var volumes = new Dictionary<string, FileStream>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var group in Entries.Where(e => e.Volume != null).GroupBy(e => e.Volume!))
            {
                task.Token.ThrowIfCancellationRequested();
                task.Dependency(group.Key);
                try
                {
                    volumes.Add(group.Key, File.OpenRead(group.Key));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    string code = ex is FileNotFoundException ? "missing_volume" : "unreadable_volume";
                    task.Error(code, group.Key, $"{Path.GetFileName(group.Key)}: {group.Count()} affected entries. {ex.Message}", group.Count());
                }
            }

            byte[] buffer = new byte[65536];
            foreach (var entry in Entries)
            {
                task.Token.ThrowIfCancellationRequested();
                if (entry.Generate != null)
                {
                    task.Write(entry.Name, entry.Generate);
                    continue;
                }
                Stream data = directory;
                long end = dataEnd;
                if (entry.Volume != null)
                {
                    if (!volumes.TryGetValue(entry.Volume, out var volume))
                        continue;
                    data = volume;
                    end = volume.Length;
                }
                if (entry.Blocks.Any(block => !block.Fits(dataStart, end)))
                {
                    task.Error("invalid_entry_range", entry.Volume ?? task.Source, $"Invalid or truncated data for {entry.Name}.");
                    continue;
                }
                task.Write(entry.Name, output =>
                {
                    if (entry.PreloadSize != 0)
                        Copy(directory, entry.PreloadOffset, entry.PreloadSize, output, buffer, task.Token);
                    foreach (var block in entry.Blocks)
                    {
                        task.Token.ThrowIfCancellationRequested();
                        if (block.Stored == block.Decoded)
                            Copy(data, block.Offset, block.Stored, output, buffer, task.Token);
                        else
                            Lzham.Decode(data, block, output);
                    }
                });
            }
        }
        finally
        {
            foreach (var volume in volumes.Values)
                volume.Dispose();
        }
    }

    private static void Copy(Stream source, long offset, long length, Stream output, byte[] buffer, CancellationToken token)
    {
        source.Position = offset;
        while (length > 0)
        {
            token.ThrowIfCancellationRequested();
            int size = (int)Math.Min(length, buffer.Length);
            source.ReadExactly(buffer, 0, size);
            output.Write(buffer, 0, size);
            length -= size;
        }
    }
}

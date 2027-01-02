namespace Pipewrench.Assets;

public readonly record struct ListedEntry(string Path, string Kind);

internal static class PackageExtraction
{
    public static ListedEntry[] ListEntries(this PackageArchive archive, CancellationToken token)
    {
        var result = new ListedEntry[archive.Entries.Count];
        int i = 0;
        foreach (var entry in archive.Entries)
        {
            token.ThrowIfCancellationRequested();
            result[i++] = new(entry.Name.Replace('\\', '/'), entry.Generate == null ? "stored" : "generated");
        }
        return result;
    }

    public static void Extract(this PackageArchive archive, AssetTask task, Stream directory)
    {
        task.Selection?.Filter(archive.Entries, task.Token);
        if (archive.Entries.Count == 0) return;

        var volumes = new Dictionary<string, FileStream>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var group in archive.Entries.Where(e => e.Volume != null).GroupBy(e => e.Volume!))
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

            foreach (var entry in archive.Entries)
            {
                task.Token.ThrowIfCancellationRequested();
                Stream data = directory;
                if (entry.Volume != null)
                {
                    if (!volumes.TryGetValue(entry.Volume, out var volume))
                        continue;
                    data = volume;
                }
                try
                {
                    archive.ValidateEntry(entry, directory, data, long.MaxValue, task.Token);
                }
                catch (InvalidDataException ex)
                {
                    task.Error("invalid_entry_range", entry.Volume ?? task.Source, ex.Message);
                    continue;
                }
                // Disk extraction streams large entries without the viewer's memory budget.
                task.Write(entry.Name, output =>
                    archive.CopyEntry(entry, directory, data, output, long.MaxValue, task.Token));
            }
        }
        finally
        {
            foreach (var volume in volumes.Values)
                volume.Dispose();
        }
    }
}

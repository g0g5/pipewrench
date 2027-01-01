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
        var archive = reader.ReadDirectory(task.Source);
        if (task.ListOnly)
            task.Entries = archive.ListEntries(task.Token);
        else
            archive.Extract(task, reader.BaseStream);
    }
}

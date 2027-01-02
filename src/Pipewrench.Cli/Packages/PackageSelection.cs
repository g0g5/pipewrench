namespace Pipewrench.Assets;

internal sealed class PackageSelection
{
    private readonly Dictionary<string, bool> selectors = new(StringComparer.OrdinalIgnoreCase);
    private int longestDirectory;
    private bool readIndex;

    public void Add(string value)
    {
        string path = value.Replace('\\', '/');
        bool directory = path.EndsWith('/');
        try { OutputPaths.ValidateRelative(directory ? path[..^1] : path); }
        catch (InvalidDataException ex) { throw new ArgumentException($"Invalid --include: {ex.Message}", ex); }
        selectors.TryAdd(path, false);
        if (directory) longestDirectory = Math.Max(longestDirectory, path.Length);
    }

    // Record matches against the index, before checking volumes or output paths.
    // Test every matching prefix even when another selector already selected the entry.
    public void Filter(List<PackageEntry> entries, CancellationToken token)
    {
        readIndex = true;
        entries.RemoveAll(entry =>
        {
            token.ThrowIfCancellationRequested();
            string path = entry.Name.Replace('\\', '/');
            bool selected = Match(path);
            for (int i = 0; i < Math.Min(path.Length, longestDirectory); i++)
                if (path[i] == '/') selected |= Match(path.AsSpan(0, i + 1));
            return !selected;
        });
    }

    private bool Match(ReadOnlySpan<char> path)
    {
        var lookup = selectors.GetAlternateLookup<ReadOnlySpan<char>>();
        if (!lookup.ContainsKey(path)) return false;
        lookup[path] = true;
        return true;
    }

    public void Report(List<Diagnostic> diagnostics)
    {
        if (!readIndex) return;
        if (!selectors.ContainsValue(true))
        {
            diagnostics.Add(new("no_matches", ".", "No archive entries matched the requested paths."));
            return;
        }
        foreach (var (path, matched) in selectors)
            if (!matched) diagnostics.Add(new("unmatched_include", path, "No archive entry matched this --include."));
    }
}

namespace Pipewrench.Assets;

internal sealed class PackageSelection
{
    private readonly Dictionary<string, bool> selectors = new(StringComparer.OrdinalIgnoreCase);
    private int longestDirectory;
    private bool readIndex;

    internal static string Validate(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        string path = value.Replace('\\', '/');
        bool directory = path.EndsWith('/');
        try { OutputPaths.ValidateRelative(directory ? path[..^1] : path); }
        catch (InvalidDataException ex) { throw new ArgumentException($"Invalid --include: {ex.Message}", ex); }
        return path;
    }

    public PackageSelection(IReadOnlyList<string> includes)
    {
        foreach (var include in includes)
        {
            var path = Validate(include);
            selectors.TryAdd(path, false);
            if (path.EndsWith('/')) longestDirectory = Math.Max(longestDirectory, path.Length);
        }
        if (selectors.Count == 0)
            throw new ArgumentException("Specify at least one path or omit the selection.", nameof(includes));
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

    public void AddDiagnostics(List<Diagnostic> diagnostics)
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

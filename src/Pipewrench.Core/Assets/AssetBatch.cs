namespace Pipewrench.Assets;

internal interface IAssetHandler
{
    bool Supports(string extension);
    IEnumerable<string> Group(IReadOnlyList<string> files, bool allowIndexFallback, CancellationToken token);
    IEnumerable<string> CompanionCandidates(string source, CancellationToken token) => [];
    void Process(AssetTask task);
}

internal sealed class AssetBatch
{
    private readonly List<Diagnostic> diagnostics = [];
    private readonly List<AssetItem> items = [];
    private readonly Dictionary<string, string> owners = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> plannedDirectories = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> inputs = new(StringComparer.OrdinalIgnoreCase);

    public bool DryRun { get; }
    public string Input { get; }
    public bool ListOnly => outputDirectory == null;
    public PackageSelection? Selection { get; }
    private readonly string? outputDirectory;
    public string Output => outputDirectory ?? throw new InvalidOperationException("Listing has no output directory.");
    public string InputRoot { get; }
    private readonly string? inputFile;
    public bool Model { get; }

    internal AssetBatch(string input, string? output, bool dryRun = false, bool model = false,
        IReadOnlyList<string>? includes = null)
    {
        Model = model;
        DryRun = dryRun;
        if (includes != null) Selection = new(includes);
        if (output != null)
            outputDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(output));
        Input = Path.TrimEndingDirectorySeparator(Path.GetFullPath(input));
        if (!File.Exists(Input) && !Directory.Exists(Input))
            throw new ArgumentException($"Input not found: {Input}");
        // Keep Input as supplied for reporting, but use physical paths for
        // discovery, companion lookup, exclusions and overwrite protection.
        bool singleFile = File.Exists(Input);
        InputRoot = OutputPaths.ResolveDirectory(singleFile ? Path.GetDirectoryName(Input)! : Input);
        string? linkedParent = null;
        if (singleFile)
        {
            inputFile = Path.Combine(InputRoot, Path.GetFileName(Input));
            if (File.GetAttributes(inputFile).HasFlag(FileAttributes.ReparsePoint) &&
                File.ResolveLinkTarget(inputFile, returnFinalTarget: true) is { } target)
            {
                inputs.Add(target.FullName);
                linkedParent = Path.GetDirectoryName(target.FullName);
            }
        }
        if (ListOnly) return;
        if (InputRoot.Equals(Output, StringComparison.OrdinalIgnoreCase) ||
            Output.Equals(linkedParent, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("In-place output is not allowed. Specify a separate -o directory.");
        OutputPaths.CheckDirectory(Output);
    }

    public AssetResult Run(IAssetHandler handler, CancellationToken token)
    {
        try
        {
            Execute(handler, token);
        }
        catch (OperationCanceledException)
        {
            diagnostics.Add(new("cancelled", ".", "Cancelled."));
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            diagnostics.Add(new("scan_error", ".", ex.Message));
        }
        return new(Input, outputDirectory, DryRun, items, diagnostics, token.IsCancellationRequested);
    }

    public string? OwnerOf(string path) => owners.GetValueOrDefault(path);

    public void RecordOutput(string path, string input)
    {
        if (DryRun)
        {
            // Simulate the directories that publishing earlier products would
            // have created. An existing directory implies all its ancestors.
            if (plannedDirectories.Contains(path))
                throw new IOException($"Planned output is a directory: {path}");

            // Walk from the root: any parent of a conflicting file is
            // already a planned directory, so a failed path adds nothing.
            int separator = path.IndexOf(Path.DirectorySeparatorChar);
            while (separator >= 0)
            {
                string parent = path[..separator];
                if (owners.ContainsKey(parent))
                    throw new IOException($"Planned output is a file: {parent}");
                plannedDirectories.Add(parent);
                separator = path.IndexOf(Path.DirectorySeparatorChar, separator + 1);
            }
        }
        owners[path] = input;
    }

    private void Execute(IAssetHandler handler, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        string[] files = inputFile != null ? [inputFile] : Scan(handler, token).ToArray();
        inputs.UnionWith(files);
        var sources = handler.Group(files, allowIndexFallback: ListOnly || Selection != null, token)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(f => Path.GetRelativePath(InputRoot, f), StringComparer.OrdinalIgnoreCase)
            .ThenBy(f => Path.GetRelativePath(InputRoot, f), StringComparer.Ordinal)
            .ToArray();
        inputs.UnionWith(sources);
        // Only ancestor outputs can reach sibling companions. Reserve them
        // before any earlier task can overwrite or manufacture a dependency.
        if (outputDirectory != null && InputRoot.StartsWith(
            Path.EndsInDirectorySeparator(Output) ? Output : Output + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase))
        {
            foreach (var source in sources)
            {
                token.ThrowIfCancellationRequested();
                inputs.UnionWith(handler.CompanionCandidates(source, token));
            }
        }
        if (sources.Length == 0) diagnostics.Add(new("no_inputs", ".", "No supported inputs found."));
        foreach (var source in sources)
        {
            token.ThrowIfCancellationRequested();
            var item = new AssetItem(Path.GetRelativePath(InputRoot, source), DryRun, Model);
            items.Add(item);
            using var task = new AssetTask(this, source, item, inputs, token);
            try
            {
                if (!handler.Supports(Path.GetExtension(source)))
                    task.Error("unsupported_input", source, "Unsupported extension.");
                else
                    handler.Process(task);
                task.Finish();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                if (item.FilesWritten > 0 || item.PlannedOutputs?.Count > 0) item.Status = "partial";
                if (ex is OperationCanceledException) throw;
                task.Error("processing_error", source, ex.Message);
            }
        }
        Selection?.AddDiagnostics(diagnostics);
    }

    private IEnumerable<string> Scan(IAssetHandler handler, CancellationToken token)
    {
        Stack<string> pending = new();
        pending.Push(InputRoot);
        while (pending.TryPop(out var dir))
        {
            token.ThrowIfCancellationRequested();
            FileSystemInfo[] children;
            try { children = new DirectoryInfo(dir).GetFileSystemInfos(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                diagnostics.Add(new("scan_error", Path.GetRelativePath(InputRoot, dir), ex.Message));
                continue;
            }
            foreach (var child in children)
            {
                if (child.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                if (child is DirectoryInfo)
                {
                    if (!child.FullName.Equals(outputDirectory, StringComparison.OrdinalIgnoreCase))
                        pending.Push(child.FullName);
                }
                else if (handler.Supports(child.Extension)) yield return child.FullName;
            }
        }
    }
}

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pipewrench.Assets;

internal interface IAssetHandler
{
    bool Supports(string extension);
    IEnumerable<string> Group(IReadOnlyList<string> files);
    IEnumerable<string> CompanionCandidates(string source) => [];
    void Process(AssetTask task);
}

internal sealed record Diagnostic(string Code, string Path, string Message,
    string? PreviousInput = null, int? AffectedEntries = null);

internal sealed class AssetItem(string input, bool preview, bool model)
{
    public string Input { get; } = input;
    public string? Format { get; set; }
    public int? Version { get; set; }
    public string Status { get; set; } = "failed";
    public int FilesWritten { get; set; }
    public int Overwritten { get; set; }
    public long? BytesWritten { get; set; } = model ? null : 0;
    public List<string> Dependencies { get; } = [];
    public List<string>? PlannedOutputs { get; } = preview ? [] : null;
    public List<string>? PlannedOverwrites { get; } = preview ? [] : null;
    public bool? OutputsUndetermined { get; set; }
    public List<Diagnostic> Diagnostics { get; } = [];
}

internal sealed record AssetError(string Command, string Error);
internal sealed record AssetReport(string Command, bool DryRun, string Input, string Output,
    Dictionary<string, int> Summary, List<AssetItem> Items, List<Diagnostic> Diagnostics);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(AssetError))]
[JsonSerializable(typeof(AssetReport))]
internal partial class AssetJson : JsonSerializerContext;

internal sealed class AssetCommand
{
    private readonly List<Diagnostic> diagnostics = [];
    private readonly List<AssetItem> items = [];
    private readonly Dictionary<string, string> owners = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> plannedDirectories = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> inputs = new(StringComparer.OrdinalIgnoreCase);

    public string Command { get; }
    public bool DryRun { get; }
    public string Input { get; }
    public string Output { get; }
    public string InputRoot { get; }
    private readonly string? inputFile;
    public bool Model => Command == "decompile";

    private AssetCommand(string[] args)
    {
        Command = args[0];
        string? input = null, output = null;
        for (int i = 1; i < args.Length; i++)
        {
            bool hasValue = i + 1 < args.Length && !args[i + 1].StartsWith('-');
            switch (args[i])
            {
                case "-i" or "--input" when input is null && hasValue:
                    input = args[++i];
                    break;
                case "-o" or "--output" when output is null && hasValue:
                    output = args[++i];
                    break;
                case "--dry-run": DryRun = true; break;
                case "--json": break;
                default: throw new ArgumentException($"Invalid or incomplete argument: {args[i]}");
            }
        }
        if (string.IsNullOrWhiteSpace(input)) throw new ArgumentException("Specify -i <input>.");
        if (string.IsNullOrWhiteSpace(output)) throw new ArgumentException("Specify -o <directory>.");
        Input = Path.TrimEndingDirectorySeparator(Path.GetFullPath(input));
        Output = Path.TrimEndingDirectorySeparator(Path.GetFullPath(output));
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
        if (InputRoot.Equals(Output, StringComparison.OrdinalIgnoreCase) ||
            Output.Equals(linkedParent, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("In-place output is not allowed. Specify a separate -o directory.");
        OutputPaths.CheckDirectory(Output);
    }

    public static int Run(string[] args, IAssetHandler handler, CancellationToken token = default)
    {
        bool json = args.Contains("--json");
        AssetCommand batch;
        try { batch = new(args); }
        catch (Exception ex) when (ex is IOException or ArgumentException or NotSupportedException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(ex.Message);
            if (json) Console.WriteLine(JsonSerializer.Serialize(new AssetError(args[0], ex.Message), AssetJson.Default.AssetError));
            return 2;
        }

        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(token);
        void Cancel(object? sender, ConsoleCancelEventArgs e)
        {
            e.Cancel = true;
            cancellation.Cancel();
        }
        Console.CancelKeyPress += Cancel;
        try
        {
            batch.Execute(handler, cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            batch.diagnostics.Add(new("cancelled", ".", "Cancelled."));
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            batch.diagnostics.Add(new("scan_error", ".", ex.Message));
        }
        finally { Console.CancelKeyPress -= Cancel; }

        batch.Report(json);
        if (cancellation.IsCancellationRequested) return 130;
        return batch.diagnostics.Count > 0 || batch.items.Any(i => i.Status is "failed" or "partial") ? 1 : 0;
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
        string[] files = inputFile != null ? [inputFile] : Scan(handler, token).ToArray();
        inputs.UnionWith(files);
        var sources = handler.Group(files)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(f => Path.GetRelativePath(InputRoot, f), StringComparer.OrdinalIgnoreCase)
            .ThenBy(f => Path.GetRelativePath(InputRoot, f), StringComparer.Ordinal)
            .ToArray();
        inputs.UnionWith(sources);
        // Only ancestor outputs can reach sibling companions. Reserve them
        // before any earlier task can overwrite or manufacture a dependency.
        string outputPrefix = Path.EndsInDirectorySeparator(Output) ? Output : Output + Path.DirectorySeparatorChar;
        if (InputRoot.StartsWith(outputPrefix, StringComparison.OrdinalIgnoreCase))
        {
            foreach (var source in sources)
            {
                token.ThrowIfCancellationRequested();
                inputs.UnionWith(handler.CompanionCandidates(source));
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
            catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
            {
                task.Error("processing_error", source, ex.Message);
                if (item.FilesWritten > 0) item.Status = "partial";
            }
        }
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
                    if (!child.FullName.Equals(Output, StringComparison.OrdinalIgnoreCase))
                        pending.Push(child.FullName);
                }
                else if (handler.Supports(child.Extension)) yield return child.FullName;
            }
        }
    }

    private void Report(bool json)
    {
        int partial = items.Count(i => i.Status == "partial");
        int failed = items.Count(i => i.Status == "failed");
        int good = items.Count - partial - failed;
        int written = items.Sum(i => i.FilesWritten);
        int replaced = items.Sum(i => i.Overwritten);
        string success = DryRun ? "planned" : "succeeded";
        foreach (var issue in diagnostics.Concat(items.SelectMany(i => i.Diagnostics)))
            Console.Error.WriteLine($"{issue.Code}: {issue.Path}: {issue.Message}");
        if (json)
        {
            var summary = new Dictionary<string, int>
            {
                ["total"] = items.Count, [success] = good, ["partial"] = partial,
                ["failed"] = failed, ["filesWritten"] = written, ["overwritten"] = replaced
            };
            var report = new AssetReport(Command, DryRun, Input, Output, summary, items, diagnostics);
            Console.WriteLine(JsonSerializer.Serialize(report, AssetJson.Default.AssetReport));
            return;
        }

        foreach (var (n, item) in items.Index())
        {
            string detail = Model ? $"MDL {item.Version}" :
                $"{item.Format}  {item.FilesWritten} files, {item.BytesWritten} bytes, {item.Overwritten} overwritten";
            Console.WriteLine($"[{n + 1}/{items.Count}] {item.Status.ToUpperInvariant(),-9} {item.Input}  {detail}");
            if (!DryRun) continue;
            foreach (string dependency in item.Dependencies) Console.WriteLine($"  Uses: {dependency}");
            foreach (string path in item.PlannedOutputs!) Console.WriteLine($"  Output: {path}");
            foreach (string path in item.PlannedOverwrites!) Console.WriteLine($"  Overwrite: {path}");
            if (item.OutputsUndetermined is true) Console.WriteLine("  Additional output names undetermined.");
        }
        Console.WriteLine($"{good} {success} · {partial} partial · {failed} failed · {written} files · {replaced} overwritten");
        Console.WriteLine($"Output: {Output}");
    }
}

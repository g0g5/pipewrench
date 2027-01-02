using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pipewrench.Assets;

internal sealed record ReportItem(string Input, string? Format, int? Version, string Status, int FilesWritten,
    int Overwritten, long? BytesWritten, IReadOnlyList<string> Dependencies, IReadOnlyList<string>? PlannedOutputs,
    IReadOnlyList<string>? PlannedOverwrites, bool? OutputsUndetermined, IReadOnlyList<Diagnostic> Diagnostics)
{
    internal static ReportItem From(AssetItem item) => new(item.Input, item.Format, item.Version, item.Status,
        item.FilesWritten, item.Overwritten, item.BytesWritten, item.Dependencies, item.PlannedOutputs,
        item.PlannedOverwrites, item.OutputsUndetermined, item.Diagnostics);
}

internal sealed record AssetError(string Command, string Error);
internal sealed record AssetReport(string Command, bool DryRun, string Input, string Output,
    Dictionary<string, int> Summary, ReportItem[] Items, IReadOnlyList<Diagnostic> Diagnostics);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(AssetError))]
[JsonSerializable(typeof(AssetReport))]
[JsonSerializable(typeof(PackageListing))]
internal partial class AssetJson : JsonSerializerContext;

internal static class AssetCommand
{
    private const string IncludePrefix = "--include=";

    private static bool IsOption(string arg) =>
        arg is "-i" or "--input" or "-o" or "--output" or "--dry-run" or "--list" or "--include"
            or "--json" or "-h" or "--help" || arg.StartsWith(IncludePrefix, StringComparison.Ordinal);

    private static AssetResult Execute(string[] args, CancellationToken token)
    {
        string command = args[0];
        bool dryRun = false, listOnly = false;
        List<string>? includes = null;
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
                case "--dry-run": dryRun = true; break;
                case "--list" when command == "upack": listOnly = true; break;
                case "--include" when command == "upack" && i + 1 < args.Length && !IsOption(args[i + 1]):
                    (includes ??= []).Add(PackageSelection.Validate(args[++i]));
                    break;
                case string arg when command == "upack" && arg.StartsWith(IncludePrefix, StringComparison.Ordinal):
                    (includes ??= []).Add(PackageSelection.Validate(arg[IncludePrefix.Length..]));
                    break;
                case "--json": break;
                default: throw new ArgumentException($"Invalid or incomplete argument: {args[i]}");
            }
        }
        if (string.IsNullOrWhiteSpace(input)) throw new ArgumentException("Specify -i <input>.");
        if (listOnly)
        {
            if (output != null || dryRun || includes != null)
                throw new ArgumentException("--list cannot be combined with -o, --dry-run or --include.");
            return AssetOperations.List(new(input), token);
        }
        if (string.IsNullOrWhiteSpace(output)) throw new ArgumentException("Specify -o <directory>.");
        return command == "decompile"
            ? AssetOperations.Decompile(new(input, output, dryRun), token)
            : AssetOperations.Extract(new(input, output, dryRun, includes), token);
    }

    public static int Run(string[] args, CancellationToken token = default)
    {
        bool json = args.Contains("--json");
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(token);
        void Cancel(object? sender, ConsoleCancelEventArgs e)
        {
            e.Cancel = true;
            cancellation.Cancel();
        }
        Console.CancelKeyPress += Cancel;
        AssetResult result;
        try { result = Execute(args, cancellation.Token); }
        catch (Exception ex) when (ex is IOException or ArgumentException or NotSupportedException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(ex.Message);
            if (json) Console.WriteLine(JsonSerializer.Serialize(new AssetError(args[0], ex.Message), AssetJson.Default.AssetError));
            return 2;
        }
        finally { Console.CancelKeyPress -= Cancel; }

        Report(args[0], result, json);
        if (cancellation.IsCancellationRequested) return 130;
        return result.HasErrors ? 1 : 0;
    }

    private static void Report(string command, AssetResult result, bool json)
    {
        var (input, output, dryRun, items, diagnostics, _) = result;
        if (output == null)
        {
            PackageListing.Print(input, items, diagnostics, json);
            return;
        }
        int partial = items.Count(i => i.Status == "partial");
        int failed = items.Count(i => i.Status == "failed");
        int good = items.Count - partial - failed;
        int written = items.Sum(i => i.FilesWritten);
        int replaced = items.Sum(i => i.Overwritten);
        string success = dryRun ? "planned" : "succeeded";
        foreach (var issue in diagnostics.Concat(items.SelectMany(i => i.Diagnostics)))
            Console.Error.WriteLine($"{issue.Code}: {issue.Path}: {issue.Message}");
        if (json)
        {
            var summary = new Dictionary<string, int>
            {
                ["total"] = items.Count, [success] = good, ["partial"] = partial,
                ["failed"] = failed, ["filesWritten"] = written, ["overwritten"] = replaced
            };
            var report = new AssetReport(command, dryRun, input, output, summary, items.Select(ReportItem.From).ToArray(), diagnostics);
            Console.WriteLine(JsonSerializer.Serialize(report, AssetJson.Default.AssetReport));
            return;
        }

        foreach (var (n, item) in items.Index())
        {
            string detail = command == "decompile" ? $"MDL {item.Version}" :
                $"{item.Format}  {item.FilesWritten} files, {item.BytesWritten} bytes, {item.Overwritten} overwritten";
            Console.WriteLine($"[{n + 1}/{items.Count}] {item.Status.ToUpperInvariant(),-9} {item.Input}  {detail}");
            if (!dryRun) continue;
            foreach (string dependency in item.Dependencies) Console.WriteLine($"  Uses: {dependency}");
            foreach (string path in item.PlannedOutputs!) Console.WriteLine($"  Output: {path}");
            foreach (string path in item.PlannedOverwrites!) Console.WriteLine($"  Overwrite: {path}");
            if (item.OutputsUndetermined is true) Console.WriteLine("  Additional output names undetermined.");
        }
        Console.WriteLine($"{good} {success} · {partial} partial · {failed} failed · {written} files · {replaced} overwritten");
        Console.WriteLine($"Output: {output}");
    }
}

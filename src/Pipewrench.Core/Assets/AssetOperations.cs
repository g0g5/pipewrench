namespace Pipewrench.Assets;

public sealed record DecompileRequest(string Input, string Output, bool DryRun = false);
/// <summary>Omit Includes to extract all entries. An explicit empty selection is invalid.</summary>
public sealed record ExtractRequest(string Input, string Output, bool DryRun = false, IReadOnlyList<string>? Includes = null);
public sealed record ListRequest(string Input);

public sealed record Diagnostic(string Code, string Path, string Message,
    string? PreviousInput = null, int? AffectedEntries = null);

public sealed class AssetItem
{
    internal AssetItem(string input, bool preview, bool model)
    {
        Input = input;
        BytesWritten = model ? null : 0;
        if (preview)
        {
            Outputs = [];
            Overwrites = [];
        }
    }

    public string Input { get; }
    public string? Format { get; internal set; }
    public int? Version { get; internal set; }
    public string Status { get; internal set; } = "failed";
    public int FilesWritten { get; internal set; }
    public int Overwritten { get; internal set; }
    public long? BytesWritten { get; internal set; }
    public IReadOnlyList<ListedEntry> Entries { get; internal set; } = [];
    public IReadOnlyList<string> Dependencies => Inputs;
    public IReadOnlyList<string>? PlannedOutputs => Outputs;
    public IReadOnlyList<string>? PlannedOverwrites => Overwrites;
    public bool? OutputsUndetermined { get; internal set; }
    public IReadOnlyList<Diagnostic> Diagnostics => Issues;

    internal List<string> Inputs { get; } = [];
    internal List<string>? Outputs { get; }
    internal List<string>? Overwrites { get; }
    internal List<Diagnostic> Issues { get; } = [];
}

public sealed record AssetResult(string Input, string? Output, bool DryRun, IReadOnlyList<AssetItem> Items,
    IReadOnlyList<Diagnostic> Diagnostics, bool Cancelled)
{
    public bool HasErrors => Diagnostics.Any(d => d.Code != "unmatched_include") ||
        Items.Any(i => i.Status is "failed" or "partial");
}

/// <summary>
/// Runs a batch synchronously. Invalid roots and selectors throw before discovery.
/// Cancellation returns the diagnostics and work already published by the batch.
/// </summary>
public static class AssetOperations
{
    public static AssetResult Decompile(DecompileRequest request, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Output);
        return new AssetBatch(request.Input, request.Output, request.DryRun, model: true).Run(new ModelHandler(), token);
    }

    public static AssetResult Extract(ExtractRequest request, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Output);
        return new AssetBatch(request.Input, request.Output, request.DryRun, includes: request.Includes)
            .Run(new PackageHandler(), token);
    }

    public static AssetResult List(ListRequest request, CancellationToken token = default) =>
        new AssetBatch(request.Input, null).Run(new PackageHandler(), token);
}

namespace Pipewrench.Assets;

// Packages publish each successful entry immediately. Model files stay staged
// until every destination is known, so a collision can reject the entire group.
internal sealed class AssetTask(AssetCommand batch, string source, AssetItem item,
    HashSet<string> inputs, Dictionary<string, string> owners, CancellationToken token) : IDisposable
{
    private sealed record Product(string Path, string Target, string? Temp);
    private readonly List<Product> products = [];
    private readonly HashSet<string> temporary = [];
    private bool errors;

    public string Source => source;
    public string InputRoot => batch.InputRoot;
    public bool DryRun => batch.DryRun;
    public CancellationToken Token => token;
    public string? Format { get => item.Format; set => item.Format = value; }
    public int? Version { get => item.Version; set => item.Version = value; }
    public bool OutputsUndetermined { set => item.OutputsUndetermined = value; }

    public void Dependency(string absolutePath)
    {
        string path = Path.GetFullPath(absolutePath);
        inputs.Add(path);
        string relative = Path.GetRelativePath(InputRoot, path);
        if (!item.Dependencies.Contains(relative, StringComparer.OrdinalIgnoreCase))
            item.Dependencies.Add(relative);
    }

    public void Error(string code, string path, string message, int? affectedEntries = null)
    {
        errors = true;
        if (Path.IsPathFullyQualified(path)) path = Path.GetRelativePath(InputRoot, path);
        item.Diagnostics.Add(new(code, path, message, AffectedEntries: affectedEntries));
    }

    private Product Prepare(string relative)
    {
        token.ThrowIfCancellationRequested();
        string path = batch.Model ? Path.Combine(Path.GetDirectoryName(item.Input)!, relative) : relative;
        string target = OutputPaths.Target(batch.Output, path, inputs);
        string? temp = null;
        if (!DryRun)
        {
            Directory.CreateDirectory(batch.Output);
            temp = Path.Combine(batch.Output, $".pipewrench-{Guid.NewGuid():N}.tmp");
            using var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write);
            temporary.Add(temp);
        }
        return new(Path.GetRelativePath(batch.Output, target), target, temp);
    }

    public string Stage(string relativePath)
    {
        if (DryRun || !batch.Model) throw new InvalidOperationException("Staging requires model conversion.");
        var product = Prepare(relativePath);
        products.Add(product);
        return product.Temp!;
    }

    public void Write(string relativePath, Action<Stream> write)
    {
        Product? product = null;
        try
        {
            product = Prepare(relativePath);
            if (!DryRun)
            {
                using var output = File.OpenWrite(product.Temp!);
                write(output);
            }
            if (batch.Model) products.Add(product);
            else Publish(product);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException
                                      or ArgumentException or NotSupportedException or OverflowException)
        {
            Error("output_error", relativePath, ex.Message);
            if (product?.Temp != null) Discard(product.Temp);
        }
    }

    public void Finish()
    {
        if (batch.Model)
        {
            foreach (var product in products)
            {
                if (!owners.TryGetValue(product.Path, out string? previous)) continue;
                item.Diagnostics.Add(new("model_output_conflict", product.Path,
                    $"{item.Input} conflicts with {previous}.", previous));
                return;
            }
            foreach (var product in products)
            {
                try { Publish(product); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
                {
                    Error("output_error", product.Path, ex.Message);
                }
            }
        }
        bool usable = DryRun ? item.PlannedOutputs!.Count > 0 : item.FilesWritten > 0;
        item.Status = errors ? usable ? "partial" : "failed" : DryRun ? "planned" : "succeeded";
    }

    private void Publish(Product product)
    {
        token.ThrowIfCancellationRequested();
        var (path, target, temp) = product;
        owners.TryGetValue(path, out string? previous);
        bool replace = File.Exists(target);
        if (DryRun)
        {
            item.PlannedOutputs!.Add(path);
            if (replace || previous != null) item.PlannedOverwrites!.Add(path);
        }
        else
        {
            // Validate again after conversion, just before replacing the destination.
            OutputPaths.Target(batch.Output, path, inputs);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            long length = new FileInfo(temp!).Length;
            File.Move(temp!, target, overwrite: true);
            temporary.Remove(temp!);
            item.FilesWritten++;
            if (replace) item.Overwritten++;
            if (!batch.Model) item.BytesWritten += length;
        }
        if (!batch.Model && previous != null && previous != item.Input)
            item.Diagnostics.Add(new("package_overwrite", path, $"{item.Input} overwrites {previous}.", previous));
        owners[path] = item.Input;
    }

    private void Discard(string path)
    {
        File.Delete(path);
        temporary.Remove(path);
    }

    public void Dispose()
    {
        foreach (string path in temporary) File.Delete(path);
    }
}

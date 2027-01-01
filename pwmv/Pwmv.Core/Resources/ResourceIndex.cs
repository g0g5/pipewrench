using Pipewrench.Assets;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Resources;

// A mount holds names and descriptors only. No handles survive indexing or decoding.
internal sealed class ResourceIndex(long maxDecodedBytes)
{
    internal const int MaxBufferBytes = 512 * 1024 * 1024;
    private static readonly char[] InvalidChars = Path.GetInvalidFileNameChars();
    private readonly List<Func<string, Resource?>> mounts = [];
    private readonly List<Warning> warnings = [];
    public IReadOnlyList<Warning> Warnings => warnings;

    public static bool IsFileError(Exception ex) => ex is IOException or UnauthorizedAccessException
        or InvalidDataException or ArgumentException or NotSupportedException or OverflowException;

    public void Missing(string path, string reason) =>
        warnings.Add(new("missing_mount", $"Cannot mount '{path}': {reason}", Path: path));

    public void Clear() => mounts.Clear();

    public Resource? Find(string virtualPath, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (Path.IsPathRooted(virtualPath)) return null;
        var parts = virtualPath.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || parts.Any(part => part.EndsWith('.') || part.EndsWith(' ') ||
            part.IndexOfAny(InvalidChars) >= 0)) return null;
        string name = string.Join('/', parts);
        foreach (var lookup in mounts)
        {
            token.ThrowIfCancellationRequested();
            if (lookup(name) is { } hit) return hit;
        }
        return null;
    }

    public void AddDirectory(string path)
    {
        mounts.Add(name =>
        {
            string candidate = path;
            try
            {
                candidate = Path.GetFullPath(name, path);
                var attributes = File.GetAttributes(candidate);
                if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0) return null;
                // Mount roots are explicit. A child junction must not redirect a virtual lookup outside one.
                for (var parent = Path.GetDirectoryName(candidate);
                     parent != null && parent.Length > path.Length;
                     parent = Path.GetDirectoryName(parent))
                {
                    if (File.GetAttributes(parent).HasFlag(FileAttributes.ReparsePoint)) return null;
                }
                return Loose(name, candidate);
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException) { return null; }
            catch (Exception ex) when (IsFileError(ex)) { throw ReadError(candidate, ex); }
        });
    }

    public Resource Loose(string name, string file) => new(name, new(file), token =>
    {
        token.ThrowIfCancellationRequested();
        try
        {
            var stream = File.OpenRead(file);
            try
            {
                if (stream.Length > maxDecodedBytes)
                    throw new InvalidDataException($"Resource exceeds {maxDecodedBytes} bytes.");
                return stream;
            }
            catch
            {
                stream.Dispose();
                throw;
            }
        }
        catch (Exception ex) when (IsFileError(ex)) { throw ReadError(file, ex); }
    });

    public void AddPackage(string file, CancellationToken token)
    {
        using var reader = new PackageReader(File.OpenRead(file), token);
        var archive = reader.ReadDirectory(file);
        var entries = new Dictionary<string, PackageEntry>(archive.Entries.Count, StringComparer.OrdinalIgnoreCase);
        var volumes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in archive.Entries)
        {
            token.ThrowIfCancellationRequested();
            if (entry.Volume is { } volume && volumes.Add(volume) && !File.Exists(volume))
                Missing(volume, "Package volume not found.");
            entries.TryAdd(entry.Name.Replace('\\', '/'), entry);
        }
        mounts.Add(name => entries.TryGetValue(name, out var entry)
            ? new Resource(name, new(file, entry.Name.Replace('\\', '/')), ct => OpenEntry(file, archive, entry, ct))
            : null);
    }

    private Stream OpenEntry(string file, PackageArchive archive, PackageEntry entry, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        try
        {
            using var directory = File.OpenRead(file);
            using var volume = entry.Volume == null ? null : File.OpenRead(entry.Volume);
            var data = volume ?? directory;
            // The native Alpha8 decoder also needs an input buffer for the complete compressed block.
            if (entry.Blocks.Any(block => block.Stored != block.Decoded && block.Stored > MaxBufferBytes))
                throw new InvalidDataException("Compressed block exceeds the in-memory buffer limit.");
            long limit = Math.Min(maxDecodedBytes, Array.MaxLength);
            int capacity = (int)archive.ValidateEntry(entry, directory, data, limit, token);
            using var buffer = new MemoryStream(capacity);
            archive.CopyEntry(entry, directory, data, buffer, limit, token);
            return new MemoryStream(buffer.GetBuffer(), 0, (int)buffer.Length, writable: false);
        }
        catch (Exception ex) when (IsFileError(ex)) { throw ReadError(entry.Volume ?? file, ex); }
    }

    private static ViewerException ReadError(string file, Exception ex) =>
        new(new("resource_read_failed", $"Cannot read '{file}': {ex.Message}", Path: file, Stage: "read"));
}

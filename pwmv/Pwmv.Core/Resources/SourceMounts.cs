using Pipewrench.Assets;
using Pipewrench.Tools;
using Pwmv.Core.Contracts;
using ValveKeyValue;

namespace Pwmv.Core.Resources;

internal sealed class SourceMounts(ResourceIndex index, string install, string gameDir,
    IReadOnlyDictionary<int, string>? steamApps)
{
    private readonly HashSet<string> packages = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyDictionary<int, string>? apps = steamApps;

    public void Load(CancellationToken token)
    {
        string file = Path.Combine(gameDir, "gameinfo.txt");
        if (!File.Exists(file))
            throw new ViewerException(new("game_dir_required", "Specify a directory containing gameinfo.txt with --game-dir.",
                2, "gameDir", Path: gameDir));
        try
        {
            using var stream = File.OpenRead(file);
            var info = KVSerializer.Create(KVSerializationFormat.KeyValues1Text).Deserialize(stream).Root;
            // KV1 enumeration, unlike keyed lookup, retains duplicate names and their order.
            bool found = false;
            foreach (var (section, fs) in info)
            {
                if (!section.Equals("FileSystem", StringComparison.OrdinalIgnoreCase) || !fs.IsCollection) continue;
                foreach (var (key, paths) in fs)
                {
                    if (!key.Equals("SearchPaths", StringComparison.OrdinalIgnoreCase) || !paths.IsCollection) continue;
                    foreach (var (ids, value) in paths)
                    {
                        token.ThrowIfCancellationRequested();
                        if (!ids.Split('+', StringSplitOptions.TrimEntries).Contains("game", StringComparer.OrdinalIgnoreCase))
                            continue;
                        found = true;
                        if (value.IsCollection) index.Missing(ids, "Expected a path.");
                        else Expand(value.ToString(), token);
                    }
                }
            }
            if (!found) index.Missing(file, "No GAME search paths.");
        }
        catch (Exception ex) when (ResourceIndex.IsFileError(ex) || ex is KeyValueException)
        {
            index.Missing(file, ex.Message);
        }
    }

    private void Expand(string path, CancellationToken token)
    {
        try
        {
            string root = install, suffix = path;
            if (path.StartsWith('|') && path.IndexOf('|', 1) is > 1 and var end)
            {
                string macro = path[1..end].ToLowerInvariant();
                suffix = path[(end + 1)..].TrimStart('/', '\\');
                if (macro == "gameinfo_path") root = gameDir;
                else if (macro.StartsWith("appid_", StringComparison.Ordinal) && int.TryParse(macro.AsSpan(6), out int id))
                {
                    apps ??= Discovery.SteamApps(message => index.Missing("Steam", message));
                    if (!apps.TryGetValue(id, out var app))
                    {
                        index.Missing(path, $"Steam AppID {id} is not installed.");
                        return;
                    }
                    root = app;
                }
                else if (macro != "all_source_engine_paths")
                {
                    index.Missing(path, "Unsupported path macro.");
                    return;
                }
            }
            if (string.IsNullOrWhiteSpace(path) || suffix.Contains('|'))
            {
                index.Missing(path, "Invalid search path.");
                return;
            }
            string full = Path.GetFullPath(suffix.Length == 0 ? "." : suffix, root);
            if (full.IndexOfAny(['*', '?']) < 0)
            {
                Mount(full, token);
                return;
            }

            string directory = Path.GetDirectoryName(full)!;
            string pattern = Path.GetFileName(full);
            var matches = Directory.EnumerateFileSystemEntries(directory, pattern)
                .Order(StringComparer.OrdinalIgnoreCase).ThenBy(p => p, StringComparer.Ordinal);
            foreach (var child in matches)
            {
                token.ThrowIfCancellationRequested();
                if (Directory.Exists(child) || IsPackage(child)) Mount(child, token, wildcard: true);
            }
        }
        catch (Exception ex) when (ResourceIndex.IsFileError(ex)) { index.Missing(path, ex.Message); }
    }

    private static bool IsPackage(string path) => PackageReader.Supports(Path.GetExtension(path));

    private void Mount(string file, CancellationToken token, bool wildcard = false)
    {
        try
        {
            if (Directory.Exists(file))
            {
                index.AddDirectory(file);
                return;
            }
            if (!IsPackage(file))
            {
                index.Missing(file, "Missing directory or unsupported package.");
                return;
            }
            string extension = Path.GetExtension(file).ToLowerInvariant();
            if (extension is ".vpk" or ".fpx")
            {
                if (File.Exists(file))
                {
                    string directory = Vpk.DirectoryFile(file, false, token, (path, _) => File.Exists(path));
                    // Let an existing index sort in its own position. Missing indexes go through
                    // the normal mount path so all orphaned volumes share one diagnostic.
                    if (wildcard && !file.Equals(directory, StringComparison.OrdinalIgnoreCase) && File.Exists(directory))
                        return;
                    file = directory;
                }
                else
                {
                    string suffix = extension == ".vpk" ? "_dir.vpk" : "_fdr.fpx";
                    string directory = file[..^extension.Length] + suffix;
                    if (File.Exists(directory)) file = directory;
                }
            }
            if (packages.Add(file)) index.AddPackage(file, token);
        }
        catch (Exception ex) when (ResourceIndex.IsFileError(ex)) { index.Missing(file, ex.Message); }
    }
}

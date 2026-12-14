using System.Text.Json;
using System.Text.Json.Serialization;
using Tomlyn;
using Tomlyn.Serialization;

namespace Pipewrench.Tools;

internal sealed record Tool
{
    public string? Name { get; set; }
    public string? Path { get; set; }
    public string? WorkingDir { get; set; }
    public string[]? Args { get; set; }
    public Dictionary<string, string>? Env { get; set; }
    public string? Mode { get; set; }

    public Tool Merge(Tool? edit)
    {
        if (edit is null) return this;
        var env = Env;
        if (edit.Env is not null)
        {
            env = new(Env ?? [], StringComparer.OrdinalIgnoreCase);
            foreach (var (key, value) in edit.Env) env[key] = value;
        }
        return new()
        {
            Name = edit.Name ?? Name,
            Path = edit.Path ?? Path,
            WorkingDir = edit.WorkingDir ?? WorkingDir,
            Args = edit.Args ?? Args,
            Env = env,
            Mode = edit.Mode ?? Mode
        };
    }

    public void Validate(bool partial)
    {
        if (!partial || Path != null) Input.Text(Path, "path");
        if (Path?.Contains("${toolDir}") == true) throw new InvalidDataException("path cannot reference ${toolDir}.");
        if (Name != null) Input.Text(Name, "name");
        if (WorkingDir != null) Input.Text(WorkingDir, "workingDir");
        if (Mode is not (null or "wait" or "detach")) throw new InvalidDataException("mode: expected wait or detach.");
        if (Args?.Any(s => s == null || s.Contains('\0')) == true) throw new InvalidDataException("args: expected strings.");
        if (Env == null) return;
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in Env)
            if (string.IsNullOrEmpty(key) || key.IndexOfAny(['=', '\0']) >= 0 || !names.Add(key) || value == null || value.Contains('\0'))
                throw new InvalidDataException($"Invalid env entry: {key}");
    }
}

internal sealed class Settings
{
    public string? Name { get; set; }
    public string? Engine { get; set; }
    public string? InstallDir { get; set; }
    public Dictionary<string, Tool> Builtins { get; set; } = [];

    public void Validate(bool partial)
    {
        if (!partial || Name != null) Input.Text(Name, "name");
        if ((!partial || Engine != null) && Engine is not ("source" or "goldsrc"))
            throw new InvalidDataException("engine: expected source or goldsrc.");
        if (!partial || InstallDir != null)
        {
            Input.Text(InstallDir, "installDir");
            if (!Path.IsPathFullyQualified(InstallDir!)) throw new InvalidDataException("installDir: expected an absolute path.");
        }
        foreach (var (id, tool) in Builtins)
        {
            Input.Id(id);
            tool.Validate(partial);
        }
    }
}

internal sealed class Profile
{
    public string Id { get; set; } = "";
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string? Template { get; set; }
    public required Settings Snapshot { get; set; }
    public Settings Overrides { get; set; } = new();
    public Dictionary<string, Tool> CustomTools { get; set; } = [];

    public string Name() => (Overrides.Name ?? Snapshot.Name)!;
    public string Engine() => (Overrides.Engine ?? Snapshot.Engine)!;
    public string Directory() => (Overrides.InstallDir ?? Snapshot.InstallDir)!;
    public IEnumerable<string> ToolIds() => Snapshot.Builtins.Keys.Concat(CustomTools.Keys);

    public Tool Effective(string id)
    {
        if (CustomTools.TryGetValue(id, out var custom)) return custom;
        if (Snapshot.Builtins.TryGetValue(id, out var tool))
            return tool.Merge(Overrides.Builtins.GetValueOrDefault(id));
        throw new InvalidDataException($"Unknown tool '{id}'. See pipewrench tool list -p {Id}.");
    }

    public void Validate()
    {
        Input.Id(Id);
        if (Template != null) Input.Id(Template);
        Snapshot.Validate(false);
        Overrides.Validate(true);
        foreach (var (id, tool) in CustomTools)
        {
            Input.Id(id);
            if (Snapshot.Builtins.ContainsKey(id)) throw new InvalidDataException($"Tool ID conflict: {id}");
            tool.Validate(false);
        }
    }
}

internal static class Input
{
    public static readonly ToolJson Json = new(new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    });

    public static string Text(string? value, string field) =>
        !string.IsNullOrWhiteSpace(value) && !value.Contains('\0') ? value : throw new InvalidDataException($"Invalid or missing {field}.");

    public static string Id(string? id)
    {
        if (Text(id, "id").Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_' and not '.') || id![0] == '-')
            throw new InvalidDataException($"Invalid id: {id}");
        return id;
    }
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = TomlIgnoreCondition.WhenWritingNull)]
[TomlSerializable(typeof(Store))]
internal partial class ProfileToml : TomlSerializerContext;

internal sealed class Store
{
    private static readonly string FileName = Path.Combine(Environment.GetEnvironmentVariable("USERPROFILE")
        ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "pipewrench", "profiles.toml");

    public Dictionary<string, Profile> Profiles { get; set; } = [];

    private string? loadedToml;

    private static string? ReadToml()
    {
        try
        {
            // Let another writer atomically replace the file while we read this version.
            using var stream = File.Open(FileName, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    public static Store Load()
    {
        var toml = ReadToml();
        if (toml == null) return new();
        var store = TomlSerializer.Deserialize(toml, ProfileToml.Default.Store)!;
        store.loadedToml = toml;
        foreach (var (id, profile) in store.Profiles)
        {
            if (id != profile.Id) throw new InvalidDataException($"Profile id mismatch: {id}");
            profile.Validate();
        }
        return store;
    }

    public void Save()
    {
        var toml = TomlSerializer.Serialize(this, ProfileToml.Default.Store);
        Directory.CreateDirectory(Path.GetDirectoryName(FileName)!);
        var temp = FileName + "." + Path.GetRandomFileName();
        try
        {
            File.WriteAllText(temp, toml);
            // Serialize only the compare-and-replace, never a form or stdin read.
            using var mutex = new Mutex("Pipewrench.Profiles", new NamedWaitHandleOptions
            {
                CurrentUserOnly = true,
                CurrentSessionOnly = false
            });
            try { mutex.WaitOne(); }
            catch (AbandonedMutexException) { /* Ownership transferred; compare against disk below. */ }
            try
            {
                if (ReadToml() != loadedToml)
                    throw new IOException("Conflict: profiles.toml changed in another process. Retry the command.");
                File.Move(temp, FileName, overwrite: true);
                loadedToml = toml;
            }
            finally { mutex.ReleaseMutex(); }
        }
        finally { File.Delete(temp); }
    }
}

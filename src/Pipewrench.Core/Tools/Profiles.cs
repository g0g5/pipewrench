using System.Text.Json;
using System.Text.Json.Serialization;
using Tomlyn;
using Tomlyn.Serialization;

namespace Pipewrench.Tools;

public sealed record Tool
{
    public string? Name { get; set; }
    public string? Path { get; set; }
    public string? WorkingDir { get; set; }
    public string[]? Args { get; set; }
    public Dictionary<string, string>? Env { get; set; }
    public string? Mode { get; set; }

    internal Tool Merge(Tool? edit)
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

public sealed class Settings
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

public sealed class Profile
{
    public string Id { get; set; } = "";
    public string? Template { get; set; }
    public required Settings Snapshot { get; set; }
    public Settings Overrides { get; set; } = new();
    public Dictionary<string, Tool> CustomTools { get; set; } = [];

    public string Name() => (Overrides.Name ?? Snapshot.Name)!;
    public string Engine() => (Overrides.Engine ?? Snapshot.Engine)!;
    public string Directory() => (Overrides.InstallDir ?? Snapshot.InstallDir)!;
    public IEnumerable<string> ToolIds() => Snapshot.Builtins.Keys.Concat(CustomTools.Keys);

    public static Profile Create(string id, Settings fields)
    {
        Input.Id(id);
        fields.Validate(partial: false);
        return new() { Id = id, Snapshot = Discovery.Probe(fields.Name!, fields.Engine!, fields.InstallDir!) };
    }

    public void Edit(Settings fields)
    {
        fields.Validate(partial: true);
        bool probe = Template == null && (fields.Engine != null && fields.Engine != Engine()
            || fields.InstallDir != null && fields.InstallDir != Directory());
        if (fields.Name != null) Overrides.Name = fields.Name;
        if (fields.Engine != null) Overrides.Engine = fields.Engine;
        if (fields.InstallDir != null) Overrides.InstallDir = fields.InstallDir;
        if (probe) Snapshot = Discovery.Probe(Snapshot.Name!, Engine(), Directory());
    }

    public void AddTool(string id, Tool tool)
    {
        Input.Id(id);
        tool.Validate(partial: false);
        if (ToolIds().Contains(id)) throw new InvalidDataException($"Tool '{id}' already exists.");
        CustomTools[id] = tool with { Name = tool.Name ?? id, Mode = tool.Mode ?? Discovery.DefaultMode(tool.Path!) };
    }

    public void EditTool(string id, Tool edit)
    {
        var current = Effective(id);
        edit.Validate(partial: true);
        if (Snapshot.Builtins.ContainsKey(id))
            Overrides.Builtins[id] = (Overrides.Builtins.GetValueOrDefault(id) ?? new Tool()).Merge(edit);
        else CustomTools[id] = current.Merge(edit);
    }

    public void RemoveTool(string id)
    {
        if (!CustomTools.Remove(id)) throw new InvalidDataException("remove requires a custom tool.");
    }

    public void ResetTool(string id)
    {
        if (!Snapshot.Builtins.ContainsKey(id)) throw new InvalidDataException("reset requires a builtin tool.");
        Overrides.Builtins.Remove(id);
    }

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
    internal static readonly string FileName = Path.Combine(Environment.GetEnvironmentVariable("USERPROFILE")
        ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "pipewrench", "profiles.toml");

    public Dictionary<string, Profile> Profiles { get; set; } = [];

    internal string? LoadedToml { get; set; }

    internal static string? ReadToml(string path)
    {
        try
        {
            // Let another writer atomically replace the file while we read this version.
            using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    public static Store Load() => Load(FileName);

    internal static Store Load(string path)
    {
        var toml = ReadToml(path);
        if (toml == null) return new();
        var store = TomlSerializer.Deserialize(toml, ProfileToml.Default.Store)!;
        store.LoadedToml = toml;
        store.Validate();
        return store;
    }

    internal void Validate()
    {
        foreach (var (id, profile) in Profiles)
        {
            if (id != profile.Id) throw new InvalidDataException($"Profile id mismatch: {id}");
            profile.Validate();
        }
    }
}

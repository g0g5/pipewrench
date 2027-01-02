using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Pipewrench.Tools;

internal sealed record SavedChange(string Action, string Id, string? Profile);
internal sealed record ProfileRow(string Id, string Name, string Engine, int ToolCount, string InstallDir);
internal sealed record ToolRow(string Id, string Name, string Type, string Status);
internal sealed record ToolDetails(string Id, string Name, string Type, string Path, string WorkingDir,
    string[] Args, Dictionary<string, string> Env, string Mode, Tool? Overrides);

[JsonSerializable(typeof(SavedChange))]
[JsonSerializable(typeof(Profile))]
[JsonSerializable(typeof(IEnumerable<ProfileRow>))]
[JsonSerializable(typeof(IEnumerable<ToolRow>))]
[JsonSerializable(typeof(ToolDetails))]
[JsonSerializable(typeof(Launch))]
[JsonSerializable(typeof(Plan[]))]
internal partial class ToolJson : JsonSerializerContext
{
    public static readonly ToolJson Cli = new(new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    });
}

internal sealed partial class ToolCommand
{
    private readonly Store store = Store.Load();
    private readonly HashSet<string> options = [];
    private readonly List<string> ids = [];
    private string? profileId;
    private string? path;
    private string[] extra = [];
    private bool Json => options.Contains("--json");
    private bool Preview => options.Contains("--dry-run");
    private bool Interactive => !Json && !options.Contains("--from-json") &&
        !Console.IsInputRedirected && !Console.IsOutputRedirected && Environment.UserInteractive;

    public static int Run(string[] args)
    {
        try { return new ToolCommand().Execute(args); }
        catch (OperationCanceledException) { return 0; }
        catch (Exception ex) when (ex is IOException or InvalidDataException or ArgumentException or
            InvalidOperationException or UnauthorizedAccessException or JsonException or Tomlyn.TomlException or
            System.ComponentModel.Win32Exception or NotSupportedException)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    private int Execute(string[] args)
    {
        string group = args[0];
        int start = 1;
        string action = group == "run" ? "run" :
            args.Length > 1 && !args[1].StartsWith('-') ? args[start++] : "list";
        string[] allowed = (group, action) switch
        {
            ("profile", "scan") => ["--all", "--dry-run"],
            ("profile", "refresh") => ["--dry-run"],
            ("profile", "create") => ["--replace", "--from-json"],
            ("profile", "edit") => ["--from-json"],
            ("profile", "list" or "show" or "delete") => [],
            ("tool", "list" or "show" or "remove" or "reset") => ["-p"],
            ("tool", "add") => ["-p", "--from-json", "--path"],
            ("tool", "edit") => ["-p", "--from-json"],
            ("run", _) => ["-p", "--dry-run", "--wait", "--detach", "--no-default-args"],
            _ => throw new InvalidDataException($"Unknown command: {group} {action}")
        };
        for (int i = start; i < args.Length; i++)
        {
            string arg = args[i] == "--profile" ? "-p" : args[i];
            if (arg == "--" && group == "run")
            {
                extra = args[(i + 1)..];
                break;
            }
            if (!arg.StartsWith('-')) ids.Add(Input.Id(arg));
            else
            {
                if (arg != "--json" && !allowed.Contains(arg)) throw new InvalidDataException($"Unexpected option: {arg}");
                if (!options.Add(arg)) throw new InvalidDataException($"Repeated option: {arg}");
                if (arg is "-p" or "--path")
                {
                    if (++i == args.Length || args[i].StartsWith('-')) throw new InvalidDataException($"Missing value for {arg}.");
                    if (arg == "-p") profileId = Input.Id(args[i]);
                    else path = Input.Text(args[i], "path");
                }
            }
        }
        if (action == "scan") return Scan();
        if (ids.Count > (action == "list" ? 0 : 1)) throw new InvalidDataException("Too many IDs.");
        var id = ids.FirstOrDefault();
        if (group == "run") return RunTool(id);
        if (action is not ("list" or "create" or "add") && id == null) throw new InvalidDataException($"Specify {group} {action} <id>.");
        if (group == "profile") return Profiles(action, id);
        return Tools(action, id, GetProfile(profileId ?? Choose(store.Profiles.Keys, "profile", "-p <profile-id>")));
    }

    private Profile GetProfile(string id) => store.Profiles.GetValueOrDefault(id)
        ?? throw new InvalidDataException($"Unknown profile '{id}'. See pipewrench profile list.");

    private string Choose(IEnumerable<string> candidates, string label, string hint)
    {
        var items = candidates.ToArray();
        if (!Interactive) throw new InvalidDataException($"Specify {hint}. Available {label}s: {string.Join(", ", items)}");
        if (items.Length == 0) throw new InvalidDataException($"No {label}s available. See pipewrench {label} list.");
        return Terminal.Choose(label, items);
    }

    private int RunTool(string? id)
    {
        if (Json && !Preview) throw new InvalidDataException("run --json requires --dry-run.");
        if (options.Contains("--wait") && options.Contains("--detach")) throw new InvalidDataException("Choose --wait or --detach.");
        if (profileId == null)
        {
            var candidates = store.Profiles.Values.Where(p => id == null || p.ToolIds().Contains(id)).Select(p => p.Id).ToArray();
            if (id != null && candidates.Length == 0)
                throw new InvalidDataException($"Unknown tool '{id}'. See pipewrench tool list -p <profile-id>.");
            profileId = id != null && candidates.Length == 1 ? candidates[0] : Choose(candidates, "profile", "-p <profile-id>");
        }
        var profile = GetProfile(profileId);
        id ??= Choose(profile.ToolIds(), "tool", "run <tool-id>");
        string? mode = options.Contains("--wait") ? "wait" : options.Contains("--detach") ? "detach" : null;
        var launch = Launch.Resolve(profile, profile.Effective(id), extra, options.Contains("--no-default-args"), mode);
        if (!Preview) return launch.Start();
        Write(launch, ToolJson.Cli.Launch);
        return 0;
    }

    private static void Write<T>(T value, JsonTypeInfo<T> type) =>
        Console.WriteLine(JsonSerializer.Serialize(value, type));

    private int Save(string action, string id, string? profile = null)
    {
        store.Save();
        if (Json) Write(new SavedChange(action, id, profile), ToolJson.Cli.SavedChange);
        else Console.WriteLine($"{action}: {id}");
        return 0;
    }

    private JsonObject ReadInput(ref string? id)
    {
        if (!options.Contains("--from-json")) return [];
        var input = JsonNode.Parse(Console.In.ReadToEnd()) as JsonObject ?? throw new InvalidDataException("Expected a JSON object.");
        if (input.Remove("id", out var value))
        {
            if (value is not JsonValue key || !key.TryGetValue<string>(out var text))
                throw new InvalidDataException("id: expected a string.");
            string jsonId = Input.Id(text);
            if (id != null && id != jsonId) throw new InvalidDataException("Command and JSON id differ.");
            id = jsonId;
        }
        foreach (var (key, node) in input)
            if (key != "template" || node != null) CheckNulls(node, key);
        return input;

        static void CheckNulls(JsonNode? node, string field)
        {
            if (node == null) throw new InvalidDataException($"Invalid null: {field}");
            if (node is JsonObject obj)
                foreach (var (key, child) in obj) CheckNulls(child, $"{field}.{key}");
        }
    }

    private int Profiles(string action, string? id)
    {
        if (action == "list")
        {
            var rows = store.Profiles.Values.Select(p =>
                new ProfileRow(p.Id, p.Name(), p.Engine(), p.ToolIds().Count(), p.Directory()));
            if (Json) Write(rows, ToolJson.Cli.IEnumerableProfileRow);
            else if (store.Profiles.Count == 0) Console.WriteLine("Run pipewrench profile scan or pipewrench profile create.");
            else foreach (var r in rows) Console.WriteLine($"{r.Id,-15} {r.Name}  {r.Engine}  {r.ToolCount} tools  {r.InstallDir}");
            return 0;
        }
        var current = action == "create" ? null : GetProfile(id!);
        switch (action)
        {
            case "show":
                if (Json) Write(current!, ToolJson.Cli.Profile);
                else ShowProfile(current!);
                return 0;
            case "delete": store.Profiles.Remove(id!); return Save(action, id!);
            case "refresh": return Refresh(current!);
        }
        var input = ReadInput(ref id);
        if (!options.Contains("--from-json"))
        {
            if (!Interactive) throw new InvalidDataException("Provide profile data via --from-json.");
            input = Terminal.ProfileForm(ref id, current);
        }
        id = Input.Id(id);
        if (current == null && !options.Contains("--replace") && store.Profiles.ContainsKey(id))
            throw new InvalidDataException($"Profile '{id}' already exists. Use --replace to replace it.");

        Profile result;
        if (current == null && input.ContainsKey("snapshot"))
        {
            result = input.Deserialize(ToolJson.Cli.Profile)!;
            result.Id = id;
        }
        else
        {
            if (input.ContainsKey("builtins")) throw new InvalidDataException("builtins belongs under snapshot.");
            var fields = input.Deserialize(ToolJson.Cli.Settings)!;
            fields.Validate(current != null);
            if (current == null)
                result = new() { Id = id, Snapshot = Discovery.Probe(fields.Name!, fields.Engine!, fields.InstallDir!) };
            else
            {
                result = current;
                bool probe = current.Template == null && (fields.Engine != null && fields.Engine != current.Engine()
                    || fields.InstallDir != null && fields.InstallDir != current.Directory());
                if (fields.Name != null) result.Overrides.Name = fields.Name;
                if (fields.Engine != null) result.Overrides.Engine = fields.Engine;
                if (fields.InstallDir != null) result.Overrides.InstallDir = fields.InstallDir;
                if (probe) result.Snapshot = Discovery.Probe(result.Snapshot.Name!, result.Engine(), result.Directory());
            }
        }
        result.Validate();
        store.Profiles[id] = result;
        return Save(action, id);
    }

    private static void ShowProfile(Profile profile)
    {
        Console.WriteLine($"{profile.Id}  {profile.Name()}  {profile.Engine()}  {profile.Directory()}");
        Console.WriteLine($"Template: {profile.Template ?? "manual"}");
        Console.WriteLine("Snapshot");
        Write(profile.Snapshot, ToolJson.Cli.Settings);
        Console.WriteLine("User overrides");
        Write(profile.Overrides, ToolJson.Cli.Settings);
        Console.WriteLine("Custom tools");
        Write(profile.CustomTools, ToolJson.Cli.DictionaryStringTool);
    }

    private int Tools(string action, string? id, Profile profile)
    {
        if (action == "list")
        {
            var rows = profile.ToolIds().Select(key =>
            {
                var tool = profile.Effective(key);
                string type = profile.CustomTools.ContainsKey(key) ? "custom" : "builtin";
                var status = File.Exists(Launch.Resolve(profile, tool).Path) ? "Ready" : "Missing";
                return new ToolRow(key, tool.Name ?? key, type, status);
            });
            if (Json) Write(rows, ToolJson.Cli.IEnumerableToolRow);
            else foreach (var r in rows) Console.WriteLine($"{r.Id,-16} {r.Type,-8} {r.Status,-8} {r.Name}");
            return 0;
        }
        var current = action == "add" ? null : profile.Effective(id!);
        bool builtin = id != null && profile.Snapshot.Builtins.ContainsKey(id);
        switch (action)
        {
            case "show":
                var plan = Launch.Resolve(profile, current!);
                Write(new ToolDetails(id!, current!.Name ?? id!, builtin ? "builtin" : "custom",
                    plan.Path, plan.WorkingDir, plan.Args, plan.Env, plan.Mode,
                    builtin ? profile.Overrides.Builtins.GetValueOrDefault(id!) : null), ToolJson.Cli.ToolDetails);
                return 0;
            case "remove":
                if (!profile.CustomTools.Remove(id!)) throw new InvalidDataException("remove requires a custom tool.");
                return Save(action, id!, profile.Id);
            case "reset":
                if (!builtin) throw new InvalidDataException("reset requires a builtin tool.");
                profile.Overrides.Builtins.Remove(id!);
                return Save(action, id!, profile.Id);
        }

        var input = ReadInput(ref id);
        if (path != null)
        {
            if (input.ContainsKey("path")) throw new InvalidDataException("Specify path only once.");
            input["path"] = path;
        }
        if (!options.Contains("--from-json") && (path == null || id == null))
        {
            if (!Interactive) throw new InvalidDataException(action == "add"
                ? "Provide <id> and --path or use --from-json." : "Use --from-json to edit a tool.");
            input = Terminal.ToolForm(ref id, current, path);
        }
        id = Input.Id(id);
        var edit = input.Deserialize(ToolJson.Cli.Tool)!;
        edit.Validate(current != null);
        if (action == "add")
        {
            if (profile.ToolIds().Contains(id)) throw new InvalidDataException($"Tool '{id}' already exists.");
            edit.Name ??= id;
            edit.Mode ??= Discovery.DefaultMode(edit.Path!);
            profile.CustomTools[id] = edit;
        }
        else if (builtin)
            profile.Overrides.Builtins[id] = (profile.Overrides.Builtins.GetValueOrDefault(id) ?? new Tool()).Merge(edit);
        else profile.CustomTools[id] = current!.Merge(edit);
        profile.Validate();
        return Save(action, id, profile.Id);
    }
}

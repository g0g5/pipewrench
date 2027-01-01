using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Pwmv.Core.Commands;
using Pwmv.Core.Contracts;

namespace Pwmv.Cli;

internal static class Arguments
{
    private static bool Assignment(string key) => key is "bodygroup" or "controller" or "blend" or "pose" or "flex";

    private static bool SignedValue(string key) => Assignment(key) ||
        key is "skin" or "skins" or "sequence" or "lod" or "columns" or "frames" or "frame" or
            "target" or "yaw" or "pitch" or "roll" or "distance" or "fov";

    private static bool Allowed(string command, string key) => key switch
    {
        "json" => true,
        "session" or "if-revision" => command is not ("open" or "list"),
        "input" or "profile" or "game-dir" or "idle-timeout" => command == "open",
        "output" => command is "open" or "step" or "set" or "reset" or "shot" or "sheet",
        "filter" => command == "inspect",
        "frames" => command is "step" or "sheet",
        "views" or "skins" or "columns" => command == "sheet",
        "size" => command is "shot" or "sheet",
        "from-json" => command == "set",
        _ => command == "set" && (Assignment(key) || Settings.Fields.Contains(key))
    };

    internal static Command Parse(string[] args, CancellationToken token)
    {
        string command = args[0];
        if (!Help.Known(command)) throw Check.Invalid("command", $"Unknown command: {command}");
        Dictionary<string, string> options = [];
        JsonObject changes = new();
        string? section = null;
        for (int i = 1; i < args.Length; i++)
        {
            string arg = args[i];
            if (command == "inspect" && section == null && !arg.StartsWith('-'))
            {
                section = arg;
                continue;
            }

            string key = arg switch
            {
                "-s" => "session", "-i" => "input", "-o" => "output", "-p" => "profile",
                _ when arg.StartsWith("--", StringComparison.Ordinal) => arg[2..],
                _ => throw Check.Invalid(arg, $"Unexpected argument: {arg}")
            };
            if (!Allowed(command, key)) throw Check.Invalid(key, $"Unknown {command} option: {arg}");
            string value = "";
            if (key is not ("json" or "from-json"))
            {
                if (++i == args.Length || string.IsNullOrWhiteSpace(value = args[i]) ||
                    value.StartsWith('-') && !(SignedValue(key) && value.Length > 1 &&
                        (char.IsAsciiDigit(value[1]) || value[1] == '.')))
                    throw Check.Invalid(key);
            }
            if (Assignment(key))
            {
                int split = value.IndexOf('=');
                if (split < 1 || split == value.Length - 1) throw Check.Invalid(key);
                string field = Settings.Plural(key);
                var map = (JsonObject)(changes[field] ??= new JsonObject());
                if (map.ContainsKey(value[..split])) throw Check.Invalid(key, $"Duplicate {key} assignment.");
                map[value[..split]] = value[(split + 1)..];
            }
            else
            {
                if (!options.TryAdd(key, value)) throw Check.Invalid(key, $"Duplicate option: {arg}");
                if (command == "set" && Settings.Fields.Contains(key))
                    changes[key] = ParseValue(key, value);
            }
        }

        string? Get(string name) => options.GetValueOrDefault(name);
        string Required(string name) => Get(name) ?? throw Check.Invalid(name);
        string? id = command is "open" or "list" ? null : Required("session");
        long? expected = null;
        if (Get("if-revision") is string revision)
            expected = long.TryParse(revision, NumberStyles.None, CultureInfo.InvariantCulture, out var n)
                ? n : throw Check.Invalid("if-revision");
        if (command == "inspect" && string.IsNullOrWhiteSpace(section)) throw Check.Invalid("section");
        OpenRequest? model = null;
        if (command == "open")
        {
            string input = Required("input");
            bool game = input.StartsWith("game:", StringComparison.OrdinalIgnoreCase);
            if (game && Get("profile") == null)
                throw new ViewerException(new("profile_required", "A game: input requires a profile.", 2, "profile"));
            model = new(game ? input : Absolute(input, "input")!, Get("profile"), Absolute(Get("game-dir"), "game-dir"));
        }
        if (options.ContainsKey("from-json"))
        {
            if (changes.Count != 0) throw Check.Invalid("from-json", "Cannot combine --from-json with settings options.");
            changes = ReadChanges(token);
        }
        if (command == "set" && changes.Count == 0) throw Check.Invalid("set", "Specify at least one setting.");
        ImageSize? size = null;
        if (Get("size") is string dimensions)
        {
            if (dimensions.Split('x', 'X') is not [var w, var h]) throw Check.Invalid("size");
            size = new(Check.Integer(w, "width", 1), Check.Integer(h, "height", 1));
        }
        string? axis = null;
        if (command == "sheet")
        {
            var axes = options.Keys.Where(k => k is "views" or "frames" or "skins").ToArray();
            if (axes.Length != 1) throw Check.Invalid("sheet", "Specify exactly one of --views, --frames or --skins.");
            axis = axes[0];
        }
        string? output = Absolute(Get("output"), "output");
        if (output != null && (!Path.GetExtension(output).Equals(".png", StringComparison.OrdinalIgnoreCase)
            || output.AsSpan(Path.GetPathRoot(output)!.Length).Contains(':')))
            throw Check.Invalid("output", "The output path must end in .png.");
        return new(command, id, expected, model, Check.Integer(Get("idle-timeout") ?? "900", "idle-timeout", 0),
            output, section, Get("filter"), command == "set" ? changes : null,
            command == "step" ? Check.Integer(Get("frames") ?? "1", "frames") : 1,
            size, axis, axis != null ? Check.List(Required(axis), axis) : null,
            Get("columns") is string columns ? Check.Integer(columns, "columns") : null);
    }

    private static string? Absolute(string? value, string field)
    {
        try { return value == null ? null : Path.GetFullPath(value); }
        catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException)
        {
            throw Check.Invalid(field, ex.Message);
        }
    }

    private static JsonNode ParseValue(string key, string value) => key switch
    {
        "frame" or "yaw" or "pitch" or "roll" or "distance" or "fov" => Check.Number(value, key),
        "target" => new JsonArray(Check.List(value, key).Select(s => (JsonNode)Check.Number(s, key)).ToArray()),
        "overlay" => new JsonArray(Check.List(value, key).Select(s => (JsonNode)s).ToArray()),
        _ => value
    };

    private static JsonObject ReadChanges(CancellationToken token)
    {
        if (!Console.IsInputRedirected) throw Check.Invalid("from-json", "Pipe a settings object to stdin.");
        using var reader = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false, true));
        try
        {
            string input = reader.ReadToEndAsync(token).WaitAsync(token).GetAwaiter().GetResult();
            var changes = JsonNode.Parse(input, documentOptions: new() { AllowDuplicateProperties = false }) as JsonObject
                ?? throw Check.Invalid("from-json", "Expected one JSON object.");
            // JsonNode defers decoding escaped strings. Reject unpaired surrogates
            // here, before any part of the request reaches the session protocol.
            ValidateStrings(changes);
            return changes;
        }
        catch (Exception ex) when (ex is JsonException or DecoderFallbackException or InvalidOperationException)
        {
            throw Check.Invalid("from-json", ex.Message);
        }
    }

    private static void ValidateStrings(JsonNode? node)
    {
        if (node is JsonObject obj)
            foreach (var pair in obj) ValidateStrings(pair.Value);
        else if (node is JsonArray array)
            foreach (var item in array) ValidateStrings(item);
        else if (node?.GetValueKind() == JsonValueKind.String)
            _ = node.GetValue<string>();
    }
}

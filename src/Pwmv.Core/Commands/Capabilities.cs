using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Commands;

// The same catalog drives both user-visible limits and validation.
internal sealed class Capabilities
{
    internal static readonly Availability Unsupported = new(false, "backend_unsupported");
    private static readonly Availability Missing = new(false, "model_missing");
    private static readonly Availability Yes = new(true);
    private static readonly Dictionary<string, string[]> KnownValues = new()
    {
        ["mode"] = ["textured", "untextured", "wireframe", "smooth", "flat", "weights", "uv", "texture"],
        ["projection"] = ["perspective", "ortho"],
        ["overlay"] = ["wireframe", "bones", "attachments", "hitboxes", "bounds", "axes", "normals", "controllers",
            "origin", "eye-position", "clip-box", "tangents", "illum-position", "physics", "constraints", "crosshair", "safe-frame"]
    };
    private readonly Dictionary<string, Feature> features;
    private readonly RenderLimits limits;
    internal Catalog Catalog { get; }

    internal Capabilities(Catalog catalog, RenderLimits limits, ViewState initial)
    {
        Catalog = catalog;
        this.limits = limits;
        features = new(catalog.Features);
        var m = initial.Model;
        var c = initial.Camera;
        Index("sequence", catalog.Sequences.Select(s => s.Item), m.Sequence);
        Index("skin", catalog.Skins, m.Skin);
        Index("lod", catalog.Lods, m.Lod);
        Index("bodygroup", catalog.BodyGroups.Select(g => g.Item), null);
        if (!Available("sequence") || !features.ContainsKey("frame"))
            features["frame"] = new(features["sequence"].Status);
        features["frame"] = features["frame"] with { Unit = "frames", Default = m.Frame is double f ? Number(f) : null };
        Options("mode", limits.Modes, Text(m.Mode));
        Options("overlay", limits.Overlays, JsonSerializer.SerializeToElement(Array.Empty<string>(), CommandJson.Default.StringArray));

        foreach (var key in new[] { "controller", "blend", "pose", "flex", "ground", "shadow" })
        {
            // No writable slot for these extensions in ModelState yet.
            if (Available(key)) features[key] = new(Unsupported);
            features.TryAdd(key, new(Unsupported));
        }
        features["view"] = new(Yes, Settings.Views.Keys.ToArray(), Default: Text("iso"));
        features["yaw"] = new(Yes, Unit: "degrees", Default: Number(c.Yaw));
        features["pitch"] = new(Yes, Unit: "degrees", Default: Number(c.Pitch));
        features["roll"] = new(Yes, Unit: "degrees", Default: Number(c.Roll));
        features["distance"] = new(Yes, Min: Settings.MinDistance, Max: Settings.MaxDistance,
            Unit: "model units", Default: Number(c.Distance));
        features["target"] = new(Yes, Unit: "model units", Default: JsonSerializer.SerializeToElement(
            new[] { c.Target.X, c.Target.Y, c.Target.Z }, CommandJson.Default.SingleArray));
        features["projection"] = new(Yes, ["perspective"], Default: Text(c.Projection));
        features["fov"] = new(Yes, Min: 0, Max: 180, Unit: "degrees", Default: Number(c.Fov));
        features["background"] = new(Yes, Unit: "#RRGGBB", Default: Text($"#{initial.Background:X6}"));
    }

    private static JsonElement Number(double n) => JsonSerializer.SerializeToElement(n, CommandJson.Default.Double);
    private static JsonElement Text(string text) => JsonSerializer.SerializeToElement(text, CommandJson.Default.String);

    private void Index(string key, IEnumerable<Choice> source, int? initial)
    {
        var items = source.ToArray();
        var status = items.Any(i => i.Status.Available) ? Yes : items.FirstOrDefault()?.Status ?? Missing;
        var feature = features.GetValueOrDefault(key) ?? new(status);
        features[key] = feature with
        {
            Status = feature.Status.Available ? status : feature.Status,
            Min = feature.Min ?? items.Min(i => (int?)i.Index),
            Max = feature.Max ?? items.Max(i => (int?)i.Index),
            Default = initial.HasValue ? Number(initial.Value) : feature.Default
        };
    }

    private void Options(string key, IReadOnlyList<string> renderer, JsonElement initial)
    {
        var feature = features.GetValueOrDefault(key) ?? new(Yes, renderer);
        string[] values = (feature.Values ?? renderer).Where(v => Option(key, v).Available).ToArray();
        features[key] = feature with
        {
            Status = !feature.Status.Available || values.Length > 0 ? feature.Status :
                feature.Values is { Count: 0 } ? Missing : Unsupported,
            Values = values, Default = initial
        };
    }

    private Availability Option(string key, string value)
    {
        if (key == "projection") return value == "perspective" ? Yes : Unsupported;
        var data = Catalog.Features.GetValueOrDefault($"{key}.{value}") ?? Catalog.Features.GetValueOrDefault(value);
        if (data is { Status.Available: false }) return data.Status;
        var feature = Catalog.Features.GetValueOrDefault(key);
        if (feature is { Status.Available: false }) return feature.Status;
        if (!(key == "mode" ? limits.Modes : limits.Overlays).Contains(value)) return Unsupported;
        return feature?.Values != null && !feature.Values.Contains(value) ? Missing : Yes;
    }

    internal bool Available(string field) => features.TryGetValue(field, out var f) && f.Status.Available;
    internal void Require(string field) => Check.Require(field, features.GetValueOrDefault(field)?.Status ?? Unsupported);

    internal void RequireOption(string key, string value)
    {
        var feature = features[key];
        if (feature.Status.Available && feature.Values!.Contains(value)) return;
        if (!KnownValues[key].Contains(value) && Catalog.Features.GetValueOrDefault(key)?.Values?.Contains(value) != true)
            throw Check.Invalid(key, $"Unknown {key} value: {value}.");
        Check.Require($"{key} {value}", Option(key, value));
    }

    internal int Resolve(string field, string value, IEnumerable<Choice> source, bool nested = false)
    {
        Require(field);
        var items = source.ToArray();
        bool numeric = int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int index);
        var matches = items.Where(i => numeric ? i.Index == index : i.Name == value).Take(2).ToArray();
        if (matches.Length > 1) throw Check.Invalid(field, $"Ambiguous {field} name '{value}'. Specify the index.");
        if (matches.Length == 0)
        {
            var min = nested ? items.Min(i => (int?)i.Index) : features[field].Min;
            var max = nested ? items.Max(i => (int?)i.Index) : features[field].Max;
            throw Check.Invalid(field, $"Unknown {field} '{value}'. Use an exact name or index in {min}..{max}.", min, max);
        }
        Check.Require(field, matches[0].Status);
        return matches[0].Index;
    }

    internal double LastFrame(ModelState model)
    {
        Require("frame");
        var sequence = Catalog.Sequences.SingleOrDefault(s => s.Item.Index == model.Sequence);
        Check.Require("frame", sequence?.Item.Status ?? Missing);
        return sequence!.MaxFrame;
    }

    internal void Describe(JsonObject result, ModelState model)
    {
        var commands = new List<string> { "state", "capabilities", "inspect", "set", "reset", "shot", "sheet", "close" };
        var axes = new List<string> { "views" };
        if (Available("frame")) { commands.Add("step"); axes.Add("frames"); }
        if (Available("skin")) axes.Add("skins");
        result["commands"] = Strings(commands);
        result["inspect"] = new JsonObject { ["sections"] = Strings(Catalog.Sections) };
        JsonObject options = new();
        foreach (var (name, f) in features)
        {
            var obj = Status(f.Status);
            if (f.Values != null) obj["values"] = Strings(f.Values);
            if (KnownValues.TryGetValue(name, out var choices))
            {
                JsonObject unavailable = new();
                foreach (string value in choices)
                {
                    var status = Option(name, value);
                    if (!status.Available) unavailable[value] = Status(status);
                }
                obj["unavailable"] = unavailable;
            }
            if (f.Min.HasValue) obj["min"] = f.Min;
            if (f.Max.HasValue) obj["max"] = f.Max;
            if (name == "frame" && Available(name))
            {
                obj["min"] = 0;
                obj["max"] = LastFrame(model);
            }
            if (name == "fov")
            {
                obj["exclusiveMin"] = true;
                obj["exclusiveMax"] = true;
            }
            if (f.Unit != null) obj["unit"] = f.Unit;
            if (f.Default.HasValue && f.Status.Available) obj["default"] = JsonNode.Parse(f.Default.Value.GetRawText());
            options[name] = obj;
        }
        result["features"] = options;
        result["image"] = new JsonObject { ["maxWidth"] = limits.Image.Width, ["maxHeight"] = limits.Image.Height };
        result["sheet"] = new JsonObject
        {
            ["axes"] = Strings(axes), ["maxCells"] = limits.MaxCells, ["maxColumns"] = limits.MaxCells,
            ["maxWidth"] = limits.Sheet.Width, ["maxHeight"] = limits.Sheet.Height
        };
    }

    internal static JsonArray Strings(IEnumerable<string> values) => new(values.Select(v => (JsonNode)v).ToArray());

    internal static JsonObject Status(Availability status)
    {
        JsonObject result = new() { ["available"] = status.Available };
        if (status.Reason != null) result["reason"] = status.Reason;
        if (status.Path != null) result["path"] = status.Path;
        return result;
    }
}

using System.Globalization;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Commands;

internal static class Settings
{
    internal static readonly Dictionary<string, (double Yaw, double Pitch)> Views = new()
    {
        ["iso"] = (-45, 35.264), ["front"] = (0, 0), ["left"] = (90, 0), ["back"] = (180, 0),
        ["right"] = (-90, 0), ["top"] = (0, 90), ["bottom"] = (0, -90)
    };

    internal static readonly string[] Fields = ["view", "yaw", "pitch", "roll", "distance", "target", "projection",
        "fov", "frame", "sequence", "skin", "lod", "mode", "overlay", "background", "ground", "shadow"];

    internal static string Plural(string key) => key == "flex" ? "flexes" : key + "s";

    internal static JsonObject Write(ViewState state, Capabilities caps)
    {
        var c = state.Camera;
        var m = state.Model;
        JsonObject settings = new()
        {
            ["yaw"] = c.Yaw, ["pitch"] = c.Pitch, ["roll"] = c.Roll,
            ["target"] = new JsonArray(c.Target.X, c.Target.Y, c.Target.Z), ["distance"] = c.Distance,
            ["projection"] = c.Projection, ["fov"] = c.Fov, ["background"] = $"#{state.Background:X6}"
        };
        if (caps.Available("mode")) settings["mode"] = m.Mode;
        if (caps.Available("overlay")) settings["overlay"] = Capabilities.Strings(m.Overlay);
        if (m.Sequence.HasValue && caps.Available("sequence")) settings["sequence"] = m.Sequence;
        if (m.Frame.HasValue && caps.Available("frame")) settings["frame"] = m.Frame;
        if (m.Skin.HasValue && caps.Available("skin")) settings["skin"] = m.Skin;
        if (m.Lod.HasValue && caps.Available("lod")) settings["lod"] = m.Lod;
        if (caps.Available("bodygroup"))
        {
            JsonObject groups = new();
            foreach (var group in caps.Catalog.BodyGroups)
                if (group.Item.Status.Available && m.Bodygroups.TryGetValue(group.Item.Index, out int index) &&
                    group.Models.Any(model => model.Index == index && model.Status.Available))
                    groups[group.Item.Index.ToString(CultureInfo.InvariantCulture)] = index;
            if (groups.Count > 0) settings["bodygroups"] = groups;
        }
        return settings;
    }

    private static double Number(JsonNode? node, string key) =>
        node?.GetValueKind() == JsonValueKind.Number ? Check.Number(node.ToString(), key) : throw Check.Invalid(key);

    private static string Text(JsonNode? node, string key)
    {
        if (node?.GetValueKind() == JsonValueKind.String && !string.IsNullOrWhiteSpace(node.GetValue<string>()))
            return node.GetValue<string>();
        throw Check.Invalid(key);
    }

    private static string Identifier(JsonNode? node, string key) =>
        node?.GetValueKind() == JsonValueKind.Number
            ? Check.Integer(node.ToString(), key).ToString(CultureInfo.InvariantCulture) : Text(node, key);

    internal static Camera Preset(Camera camera, string name)
    {
        if (!Views.TryGetValue(name, out var view)) throw Check.Invalid("view", $"Unknown view: {name}.");
        return camera with { Yaw = view.Yaw, Pitch = view.Pitch, Roll = 0 };
    }

    // CameraTransform uses float distance and a near plane at distance * 1e-5f.
    // The near plane must round to at least one positive float subnormal.
    internal static readonly double MinDistance = (Math.Floor(0.5 / 1e-5f) + 1) * float.Epsilon;
    internal const double MaxDistance = float.MaxValue;

    private static Camera SetCamera(JsonObject changes, Camera camera)
    {
        if (changes.ContainsKey("view"))
        {
            if (changes.ContainsKey("yaw") || changes.ContainsKey("pitch") || changes.ContainsKey("roll"))
                throw Check.Invalid("view", "Cannot combine a view preset with angles.");
            camera = Preset(camera, Text(changes["view"], "view"));
        }
        double Read(string key, double previous) => changes.ContainsKey(key) ? Number(changes[key], key) : previous;
        Vector3 target = camera.Target;
        if (changes.ContainsKey("target"))
        {
            if (changes["target"] is not JsonArray { Count: 3 } t) throw Check.Invalid("target");
            float Component(int i)
            {
                float value = (float)Number(t[i], "target");
                return float.IsFinite(value) ? value : throw Check.Invalid("target");
            }
            target = new(Component(0), Component(1), Component(2));
        }
        double distance = Read("distance", camera.Distance), fov = Read("fov", camera.Fov);
        if (distance < MinDistance || distance > MaxDistance)
            throw Check.Invalid("distance", $"Distance must be in {MinDistance}..{MaxDistance}.", MinDistance, MaxDistance);
        if (fov is <= 0 or >= 180) throw Check.Invalid("fov", "FOV must be between 0 and 180 degrees (exclusive).", 0, 180);
        return camera with
        {
            Target = target, Distance = distance, Fov = fov, Yaw = Read("yaw", camera.Yaw),
            Pitch = Read("pitch", camera.Pitch), Roll = Read("roll", camera.Roll)
        };
    }

    private static IReadOnlyDictionary<int, int> Bodygroups(JsonNode? node, ModelState model, Capabilities caps)
    {
        if (node is not JsonObject values || values.Count == 0) throw Check.Invalid("bodygroups");
        Dictionary<int, int> result = new(model.Bodygroups);
        HashSet<int> seen = [];
        foreach (var (key, value) in values)
        {
            var groups = caps.Catalog.BodyGroups;
            int id = caps.Resolve("bodygroup", key, groups.Select(g => g.Item));
            if (!seen.Add(id)) throw Check.Invalid("bodygroup", $"Duplicate assignment for bodygroup {id}.");
            result[id] = caps.Resolve("bodygroup", Identifier(value, "bodygroup"),
                groups.Single(g => g.Item.Index == id).Models, nested: true);
        }
        return result;
    }

    private static string[] Overlay(JsonNode? node, Capabilities caps)
    {
        if (node is not JsonArray array) throw Check.Invalid("overlay");
        string[] values = array.Select(item => Text(item, "overlay")).ToArray();
        if (values is ["none"]) return [];
        if (values.Contains("none") || values.Distinct().Count() != values.Length)
            throw Check.Invalid("overlay", "Use unique overlays or 'none' alone.");
        foreach (string value in values) caps.RequireOption("overlay", value);
        return values;
    }

    // Build the same settings patch as a session request, without parsing command-line text or serializing it.
    internal static ViewState Merge(ViewState current, ViewerPose? pose, ViewerCamera? camera, Capabilities caps)
    {
        JsonObject patch = new();
        if (pose?.Sequence is int sequence) patch["sequence"] = sequence;
        if (pose?.Frame is double frame) patch["frame"] = Finite(frame, "frame");
        if (pose?.Skin is int skin) patch["skin"] = skin;
        if (pose?.Lod is int lod) patch["lod"] = lod;
        if (pose?.Bodygroups is { Count: > 0 } groups)
        {
            JsonObject values = new();
            foreach (var (group, model) in groups) values[group.ToString(CultureInfo.InvariantCulture)] = model;
            patch["bodygroups"] = values;
        }
        if (camera != null)
        {
            var target = camera.Target;
            patch["target"] = new JsonArray(Finite(target.X, "target"), Finite(target.Y, "target"), Finite(target.Z, "target"));
            patch["distance"] = Finite(camera.Distance, "distance");
            patch["yaw"] = Finite(camera.Yaw, "yaw");
            patch["pitch"] = Finite(camera.Pitch, "pitch");
            patch["roll"] = Finite(camera.Roll, "roll");
            patch["fov"] = Finite(camera.Fov, "fov");
        }
        if (patch.Count == 0) throw Check.Invalid("set", "Specify a pose or camera.");
        return Merge(current, patch, caps);

        static double Finite(double value, string field) => double.IsFinite(value) ? value : throw Check.Invalid(field);
    }

    internal static ViewState Merge(ViewState current, JsonObject patch, Capabilities caps)
    {
        var model = current.Model;
        uint background = current.Background;
        foreach (var (key, value) in patch)
        {
            if (value == null) throw Check.Invalid(key);
            switch (key)
            {
                case "sequence":
                    var id = caps.Resolve(key, Identifier(value, key), caps.Catalog.Sequences.Select(s => s.Item));
                    if (model.Sequence != id) model = model with { Sequence = id, Frame = 0 };
                    break;
                case "skin":
                    model = model with { Skin = caps.Resolve(key, Identifier(value, key), caps.Catalog.Skins) };
                    break;
                case "lod":
                    if (value.ToString() == "auto") Check.Require("lod auto", Capabilities.Unsupported);
                    model = model with { Lod = caps.Resolve(key, Identifier(value, key), caps.Catalog.Lods) };
                    break;
                case "bodygroups":
                    model = model with { Bodygroups = Bodygroups(value, model, caps) };
                    break;
                case "mode":
                    var mode = Text(value, key);
                    caps.RequireOption(key, mode);
                    model = model with { Mode = mode };
                    break;
                case "overlay":
                    model = model with { Overlay = Overlay(value, caps) };
                    break;
                case "projection":
                    caps.RequireOption(key, Text(value, key));
                    break;
                case "background":
                    var color = Text(value, key);
                    if (color.Length != 7 || color[0] != '#' ||
                        !uint.TryParse(color.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out background))
                        throw Check.Invalid(key, "Expected #RRGGBB.");
                    break;
                case "controllers" or "poses" or "blends" or "flexes":
                    if (value is not JsonObject { Count: > 0 }) throw Check.Invalid(key);
                    caps.Require(key == "flexes" ? "flex" : key[..^1]);
                    break;
                case "ground" or "shadow":
                    if (Text(value, key) is not ("on" or "off")) throw Check.Invalid(key);
                    caps.Require(key);
                    break;
                default:
                    if (!Fields.Contains(key)) throw Check.Invalid(key, $"Unknown setting: {key}.");
                    break;
            }
        }
        if (patch.ContainsKey("frame"))
        {
            caps.Require("frame");
            model = model with { Frame = Number(patch["frame"], "frame") };
        }
        return new(model, SetCamera(patch, current.Camera), background);
    }

    internal static double Frame(double frame, double max)
    {
        if (frame < 0 || frame > max)
            throw new ViewerException(new("frame_out_of_range", $"Frame {frame} is outside 0..{max}.",
                2, "frame", Min: 0, Max: max));
        return frame;
    }
}

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Commands;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(Origin))]
[JsonSerializable(typeof(GameContext))]
[JsonSerializable(typeof(IReadOnlyList<Dependency>))]
[JsonSerializable(typeof(Warning[]))]
[JsonSerializable(typeof(double))]
[JsonSerializable(typeof(float[]))]
[JsonSerializable(typeof(string[]))]
internal sealed partial class CommandJson : JsonSerializerContext;

// One accumulator per result. Keep material indices until all cells are sampled,
// without retaining the cells' mesh and pose buffers.
internal sealed class WarningSummary
{
    private readonly Dictionary<Warning, HashSet<int>> materials = [];
    private readonly List<Warning> summaries = [];

    internal void Add(SceneFrame frame)
    {
        summaries.AddRange(frame.Pose.Warnings);
        summaries.AddRange(frame.Warnings);
        foreach (var mesh in frame.Meshes)
        foreach (var warning in mesh.Material.Warnings)
        {
            var reason = warning with { Count = null };
            if (!materials.TryGetValue(reason, out var indices)) materials[reason] = indices = [];
            indices.Add(mesh.Material.Index);
        }
    }

    internal JsonNode? ToJson(ModelInfo info) =>
        JsonSerializer.SerializeToNode(Collect(info), CommandJson.Default.WarningArray);

    internal Warning[] Collect(ModelInfo info)
    {
        // Summaries with no individual IDs can overlap the material details or
        // repeat between cells. Use the largest known count for each exact reason.
        var details = materials.Select(pair => pair.Key with { Count = pair.Value.Count });
        return info.Warnings.Concat(summaries).Concat(details)
            .GroupBy(w => w with { Count = null })
            .Select(g => g.Key with { Count = g.Max(w => w.Count) }).ToArray();
    }
}

internal static class Results
{
    internal static JsonObject Header(string command, string id, long revision) =>
        new() { ["command"] = command, ["session"] = id, ["revision"] = revision };

    internal static void Identity(JsonObject data, ModelInfo info)
    {
        data["profile"] = info.Context.Profile ?? info.Request.Profile;
        data["engine"] = info.Engine;
        data["backend"] = info.Backend;
        data["baseline"] = info.Baseline;
        data["model"] = info.Request.Input;
    }

    private static void EnvironmentInfo(JsonObject data, ModelInfo info)
    {
        data["input"] = info.Request.Input;
        data["version"] = info.Version;
        data["origin"] = JsonSerializer.SerializeToNode(info.Origin, CommandJson.Default.Origin);
        data["gameDir"] = info.Context.GameDir;
        data["environment"] = JsonSerializer.SerializeToNode(info.Context, CommandJson.Default.GameContext);
        data["dependencies"] = JsonSerializer.SerializeToNode(info.Dependencies, CommandJson.Default.IReadOnlyListDependency);
    }

    internal static void State(JsonObject data, ModelInfo info, ViewState view, Capabilities caps)
    {
        EnvironmentInfo(data, info);
        data["settings"] = Settings.Write(view, caps);
        if (view.Model.Sequence.HasValue) data["sequence"] = view.Model.Sequence;
        if (view.Model.Frame.HasValue) data["frame"] = view.Model.Frame;
        if (view.Model.Skin.HasValue) data["skin"] = view.Model.Skin;
    }

    internal static void Inspect(JsonObject data, Command command, IScene scene, SceneFrame frame,
        Capabilities caps, CancellationToken token)
    {
        string section = command.Section!;
        if (!caps.Catalog.Sections.Contains(section))
        {
            if (caps.Catalog.Features.TryGetValue(section, out var feature)) Check.Require(section, feature.Status);
            if (section is "model" or "sequences" or "events" or "skins" or "bodygroups" or "controllers"
                or "poses" or "flexes" or "bones" or "attachments" or "hitboxes" or "materials" or "textures"
                or "lods" or "physics")
                Check.Require(section, Capabilities.Unsupported);
            throw Check.Invalid("section", $"Unknown section: {section}.");
        }
        var inspection = scene.Inspect(section, frame, token);
        if (command.Filter != null && !inspection.SupportsFilter)
            throw Check.Invalid("filter", $"Section '{section}' does not support --filter.");
        data["section"] = section;
        JsonArray rows = [];
        foreach (var row in inspection.Rows)
        {
            token.ThrowIfCancellationRequested();
            if (command.Filter != null && row.Name?.Contains(command.Filter, StringComparison.OrdinalIgnoreCase) != true)
                continue;
            var fields = Capabilities.Status(row.Status);
            if (row.Index.HasValue) fields["index"] = row.Index;
            if (row.Name != null) fields["name"] = row.Name;
            foreach (var field in row.Fields.EnumerateObject())
                fields[field.Name] = JsonNode.Parse(field.Value.GetRawText());
            if (!inspection.IsList)
            {
                if (section == "model")
                {
                    Identity(fields, scene.Info);
                    EnvironmentInfo(fields, scene.Info);
                }
                data[section] = fields;
                return;
            }
            rows.Add((JsonNode)fields);
        }
        data["items"] = rows;
    }
}

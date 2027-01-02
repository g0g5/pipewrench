using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Source;

[JsonSerializable(typeof(JsonObject))]
internal sealed partial class SourceJson : JsonSerializerContext;

internal sealed partial class SourceScene
{
    public Inspection Inspect(string section, SceneFrame frame, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var pose = frame.Pose;
        var state = frame.State;
        var sequences = sampler.Sequences(state);
        IEnumerable<InspectRow> entries = section switch
        {
            "model" => [Model(frame)],
            "sequences" => sequences.Select(SequenceRow),
            "events" => sequences.SelectMany(Events),
            "skins" => skins.Select(s => Row(s, new()
            {
                ["textures"] = new JsonArray(mdl.theSkinFamilies[s.Index].Select(i => (JsonNode)(int)i).ToArray())
            })),
            "bodygroups" => groups.Select(g => Row(g.Item, new()
            {
                ["base"] = mdl.theBodyParts[g.Item.Index].@base,
                ["selected"] = state.Bodygroups[g.Item.Index],
                ["models"] = new JsonArray(g.Models.Select(m => (JsonNode)new JsonObject
                {
                    ["index"] = m.Index, ["name"] = m.Name, ["available"] = m.Status.Available
                }).ToArray())
            })),
            "lods" => lods.Select(l => Row(l, new()
            {
                ["switchPoint"] = geometry.Levels[l.Index].SwitchPoint,
                ["vertices"] = geometry.Levels[l.Index].Meshes.Sum(m => m.RawVertices.Length),
                ["triangles"] = geometry.Levels[l.Index].Meshes.Sum(m => m.Indices.Length / 3)
            })),
            "bones" => pose.Bones.Select(b => Row(b.Index, b.Name, new()
            {
                ["parent"] = b.Parent, ["toModel"] = Matrix(b.ToModel)
            })),
            "attachments" => pose.Attachments.Select(a => Row(a.Index, a.Name, new()
            {
                ["bone"] = a.Bone, ["toModel"] = Matrix(a.ToModel)
            })),
            "hitboxes" => pose.Hitboxes.Select(h => Row(h.Index, h.Name, new()
            {
                ["set"] = h.Set, ["setName"] = mdl.theHitboxSets[h.Set].theName,
                ["group"] = mdl.theHitboxSets[h.Set].theHitboxes[h.Index].groupIndex,
                ["bone"] = h.Bone, ["min"] = Vector(h.Min), ["max"] = Vector(h.Max),
                ["toModel"] = Matrix(pose.Bones[h.Bone].ToModel)
            })),
            "controllers" => (mdl.theBoneControllers ?? []).Select((c, i) => Row(i, null, new()
            {
                ["bone"] = c.boneIndex, ["type"] = c.type, ["min"] = c.startBlah,
                ["max"] = c.endBlah, ["rest"] = c.restIndex, ["input"] = c.inputField
            })),
            "poses" => library.Parameters.Select((p, i) => Row(i, p.theName, new()
            {
                ["min"] = p.startingValue, ["max"] = p.endingValue,
                ["loop"] = p.loopingRange, ["default"] = SourceBlend.DefaultValue(p)
            })),
            "flexes" => (mdl.theFlexControllers ?? []).Select((f, i) => Row(i, f.theName, new()
            {
                ["type"] = f.theType, ["min"] = f.min, ["max"] = f.max
            })),
            "materials" => VisibleMaterials(frame).Select(MaterialRow),
            "textures" => VisibleMaterials(frame).SelectMany(Textures),
            _ => throw new ViewerException(new("unsupported_feature", $"Unknown section {section}.",
                Field: "section", Reason: "backend_unsupported"))
        };
        List<InspectRow> rows = [];
        foreach (var row in entries)
        {
            token.ThrowIfCancellationRequested();
            rows.Add(row);
        }
        return new(section != "model", section is not ("model" or "skins" or "lods" or "controllers"), rows);
    }

    private static InspectRow Row(int? index, string? name, JsonObject fields) =>
        new(index, name, Available, JsonSerializer.SerializeToElement(fields, SourceJson.Default.JsonObject));

    private static InspectRow Row(Choice item, JsonObject fields) =>
        new(item.Index, item.Name, item.Status, JsonSerializer.SerializeToElement(fields, SourceJson.Default.JsonObject));

    private static JsonArray Vector(Vector3 v) => new(v.X, v.Y, v.Z);
    private static JsonArray Matrix(Matrix4x4 m) => new(
        m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24,
        m.M31, m.M32, m.M33, m.M34, m.M41, m.M42, m.M43, m.M44);
    private static JsonArray Strings(IReadOnlyList<string> values) => new(values.Select(s => (JsonNode)s).ToArray());

    private InspectRow Model(SceneFrame frame)
    {
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var mesh in frame.Meshes)
        foreach (int i in mesh.Indices.Span)
        {
            var point = mesh.Vertices.Span[i].Position;
            min = Vector3.Min(min, point);
            max = Vector3.Max(max, point);
        }
        return Row(null, mdl.theModelName, new()
        {
            ["version"] = Info.Version, ["meshes"] = frame.Meshes.Count,
            ["vertices"] = frame.Meshes.Sum(m => m.Vertices.Length),
            ["triangles"] = frame.Meshes.Sum(m => m.Indices.Length / 3),
            ["bounds"] = frame.Meshes.Count == 0 ? null : new JsonObject { ["min"] = Vector(min), ["max"] = Vector(max) },
            ["bones"] = frame.Pose.Bones.Count, ["sequences"] = library.Clips.Count,
            ["skins"] = skins.Length, ["bodygroups"] = groups.Length, ["lods"] = lods.Length
        });
    }

    private InspectRow SequenceRow(Sequence sequence)
    {
        var clip = library.Clips[sequence.Item.Index];
        JsonArray axes = [];
        var desc = clip.Sequence;
        for (int i = 0; i < 2; i++)
        {
            if (desc.groupSize[i] < 2) continue;
            JsonArray keys = [];
            if (desc.thePoseKeys is { Count: > 0 } values)
            {
                int first = i == 0 ? 0 : desc.groupSize[0];
                for (int k = 0; k < desc.groupSize[i]; k++) keys.Add((JsonNode)values[first + k]);
            }
            axes.Add((JsonNode)new JsonObject
            {
                ["index"] = i, ["size"] = desc.groupSize[i], ["pose"] = clip.Group.PoseIndex(desc.paramIndex[i]),
                ["start"] = desc.paramStart[i], ["end"] = desc.paramEnd[i], ["keys"] = keys
            });
        }
        return Row(sequence.Item, new()
        {
            ["source"] = clip.Group.Path, ["localIndex"] = clip.LocalIndex,
            ["activity"] = clip.Sequence.theActivityName, ["activityIndex"] = clip.Sequence.activity,
            ["frameCount"] = sequence.FrameCount, ["maxFrame"] = sequence.MaxFrame, ["fps"] = sequence.Fps,
            ["duration"] = sequence.Duration, ["looping"] = sequence.Looping,
            ["blends"] = clip.Sequence.blendCount, ["blendAxes"] = axes, ["flags"] = clip.Sequence.flags
        });
    }

    private IEnumerable<InspectRow> Events(Sequence sequence)
    {
        var clip = library.Clips[sequence.Item.Index];
        return (clip.Sequence.theEvents ?? []).Select((e, i) => Row(new Choice(i, e.theName, sequence.Item.Status), new()
        {
            ["sequence"] = sequence.Item.Index, ["event"] = e.eventIndex, ["type"] = e.eventType,
            ["cycle"] = e.cycle, ["frame"] = e.cycle * sequence.MaxFrame, ["options"] = Text(e.options)
        }));
    }

    private static IEnumerable<Material> VisibleMaterials(SceneFrame frame) =>
        frame.Meshes.Select(m => m.Material).DistinctBy(m => m.Index).OrderBy(m => m.Index);

    private InspectRow MaterialRow(Material material) => Row(material.Index, material.Name, new()
    {
        ["shader"] = material.Shader, ["program"] = material.Program, ["blend"] = material.Blend.ToString(),
        ["doubleSided"] = material.DoubleSided, ["alphaCutoff"] = material.AlphaCutoff,
        ["unsupported"] = Strings(material.Unsupported), ["missing"] = Strings(material.Missing),
        ["textures"] = Strings(materials.Describe(material).Select(t => t.Path).ToArray()),
        ["warnings"] = new JsonArray(material.Warnings.Select(w => (JsonNode)new JsonObject
        {
            ["code"] = w.Code, ["message"] = w.Message, ["path"] = w.Path
        }).ToArray())
    });

    private IEnumerable<InspectRow> Textures(Material material) =>
        materials.Describe(material).Select((t, i) => Row(material.Index, t.Path, new()
        {
            ["material"] = material.Name, ["slot"] = i, ["path"] = t.Path,
            ["width"] = t.Width, ["height"] = t.Height, ["flags"] = t.Flags,
            ["frames"] = t.Frames, ["levels"] = t.Levels, ["srgb"] = t.Srgb, ["isCube"] = t.IsCube
        }));
}

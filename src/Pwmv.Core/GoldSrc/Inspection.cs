using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.GoldSrc;

[JsonSerializable(typeof(JsonObject))]
internal sealed partial class StudioJson : JsonSerializerContext;

internal sealed partial class GoldScene
{
    private static JsonArray Coordinates(Vector3 v) => new(v.X, v.Y, v.Z);

    private static JsonArray Matrix(Matrix4x4 m) => new(
        m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24,
        m.M31, m.M32, m.M33, m.M34, m.M41, m.M42, m.M43, m.M44);

    private JsonObject Statistics(SceneFrame frame, CancellationToken token)
    {
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        int vertices = 0, triangles = 0;
        foreach (var mesh in frame.Meshes)
        {
            token.ThrowIfCancellationRequested();
            vertices += mesh.Vertices.Length;
            triangles += mesh.Indices.Length / 3;
            foreach (var v in mesh.Vertices.Span)
            {
                min = Vector3.Min(min, v.Position);
                max = Vector3.Max(max, v.Position);
            }
        }
        return new()
        {
            ["vertexCount"] = vertices, ["triangleCount"] = triangles,
            ["boneCount"] = main.boneCount, ["sequenceCount"] = main.sequenceCount,
            ["textureCount"] = materials.Length, ["bodygroupCount"] = main.bodyPartCount,
            ["bounds"] = vertices == 0 ? null : new JsonObject { ["min"] = Coordinates(min), ["max"] = Coordinates(max) },
            ["eyePosition"] = Coordinates(Vector(main.eyePosition))
        };
    }

    public Inspection Inspect(string section, SceneFrame frame, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        List<InspectRow> rows = [];
        void Add(int? index, string? name, JsonObject fields, Availability? status = null)
        {
            token.ThrowIfCancellationRequested();
            rows.Add(new(index, string.IsNullOrEmpty(name) ? null : name, status ?? Yes,
                JsonSerializer.SerializeToElement(fields, StudioJson.Default.JsonObject)));
        }

        switch (section)
        {
            case "model":
                Add(null, null, Statistics(frame, token));
                break;
            case "sequences":
                foreach (var s in catalog.Sequences)
                {
                    var desc = main.theSequences[s.Item.Index];
                    JsonArray blends = [];
                    for (int i = 0; i < 2; i++)
                        if (desc.blendType[i] != 0)
                            blends.Add((JsonNode)new JsonObject
                            {
                                ["index"] = i, ["type"] = desc.blendType[i], ["start"] = desc.blendStart[i],
                                ["end"] = desc.blendEnd[i], ["active"] = i == 0 ? desc.blendCount > 1 : desc.blendCount == 4
                            });
                    Add(s.Item.Index, s.Item.Name, new()
                    {
                        ["frameCount"] = s.FrameCount, ["maxFrame"] = s.MaxFrame, ["fps"] = s.Fps,
                        ["duration"] = s.Duration, ["looping"] = s.Looping, ["group"] = desc.groupIndex,
                        ["activity"] = desc.activityId, ["activityWeight"] = desc.activityWeight,
                        ["blendCount"] = desc.blendCount, ["blends"] = blends
                    }, s.Item.Status);
                }
                break;
            case "events":
                foreach (var s in catalog.Sequences)
                {
                    var desc = main.theSequences[s.Item.Index];
                    for (int i = 0; i < desc.eventCount; i++)
                    {
                        var e = desc.theEvents[i];
                        Add(i, null, new()
                        {
                            ["sequence"] = s.Item.Index, ["event"] = e.eventIndex, ["type"] = e.eventType,
                            ["frame"] = e.frameIndex, ["options"] = e.theOptions
                        }, s.Item.Status);
                    }
                }
                break;
            case "bones":
                foreach (var b in frame.Pose.Bones)
                    Add(b.Index, b.Name, new() { ["parent"] = b.Parent, ["toModel"] = Matrix(b.ToModel) });
                break;
            case "attachments":
                foreach (var a in frame.Pose.Attachments)
                    Add(a.Index, a.Name, new() { ["bone"] = a.Bone, ["toModel"] = Matrix(a.ToModel) });
                break;
            case "hitboxes":
                foreach (var h in frame.Pose.Hitboxes)
                    Add(h.Index, h.Name, new()
                    {
                        ["set"] = h.Set, ["bone"] = h.Bone, ["group"] = main.theHitboxes[h.Index].groupIndex,
                        ["min"] = Coordinates(h.Min), ["max"] = Coordinates(h.Max)
                    });
                break;
            case "controllers":
                for (int i = 0; i < main.boneControllerCount; i++)
                {
                    var c = main.theBoneControllers[i];
                    Add(i, null, new()
                    {
                        ["bone"] = c.boneIndex, ["channel"] = c.index, ["type"] = c.type,
                        ["start"] = c.startAngleDegrees, ["end"] = c.endAngleDegrees,
                        ["unit"] = Rotary(c) ? "degrees" : "model units", ["rest"] = c.restIndex,
                        ["defaultByte"] = InitialControl(c)
                    });
                }
                break;
            case "bodygroups":
                foreach (var b in catalog.BodyGroups)
                {
                    JsonArray choices = [];
                    foreach (var m in b.Models)
                        choices.Add((JsonNode)new JsonObject { ["index"] = m.Index, ["name"] = m.Name });
                    Add(b.Item.Index, b.Item.Name, new()
                    {
                        ["base"] = main.theBodyParts[b.Item.Index].@base, ["models"] = choices,
                        ["selected"] = frame.State.Bodygroups.GetValueOrDefault(b.Item.Index)
                    });
                }
                break;
            case "skins":
                if (textures == null) Add(null, null, new(), textureStatus);
                foreach (var skin in catalog.Skins)
                {
                    JsonArray mapping = [];
                    foreach (var entry in textures!.theSkinFamilies[skin.Index]) mapping.Add((JsonNode)(int)entry);
                    Add(skin.Index, skin.Name, new() { ["textures"] = mapping });
                }
                break;
            case "materials":
            case "textures":
                if (textures == null && section == "textures") Add(null, null, new() { ["fallback"] = "untextured" }, textureStatus);
                if (textures == null && section == "materials")
                    foreach (var m in frame.Meshes.Select(m => m.Material).DistinctBy(m => m.Index))
                        Add(m.Index, m.Name, new() { ["shader"] = m.Shader, ["program"] = frame.State.Mode,
                            ["fallback"] = "untextured" }, textureStatus);
                foreach (var m in materials)
                {
                    var t = textures!.theTextures[m.Index];
                    JsonObject fields = new() { ["flags"] = t.flags, ["width"] = t.width, ["height"] = t.height };
                    if (section == "materials")
                    {
                        fields["shader"] = m.Shader;
                        fields["program"] = frame.State.Mode == "textured" ? m.Program : frame.State.Mode;
                        fields["blend"] = frame.State.Mode == "textured" ? m.Blend.ToString().ToLowerInvariant() : "opaque";
                        fields["texture"] = m.Index;
                        fields["active"] = frame.Meshes.Any(mesh => mesh.Material.Index == m.Index);
                        fields["masked"] = (t.flags & Masked) != 0;
                        fields["chrome"] = (t.flags & Chrome) != 0;
                        fields["flatShade"] = (t.flags & FlatShade) != 0;
                        fields["fullBright"] = (t.flags & FullBright) != 0;
                    }
                    Add(m.Index, m.Name, fields);
                }
                break;
            default:
                throw new ViewerException(new("unsupported_feature", $"Unknown section {section}.", 2, "section"));
        }
        return new(section != "model", section is "bones" or "attachments" or "bodygroups" or "sequences"
            or "materials" or "textures", rows);
    }
}

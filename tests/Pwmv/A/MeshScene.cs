using System.Numerics;
using System.Text.Json;
using Pwmv.Core.Contracts;

namespace Pipewrench.Tests.Pwmv.A;

// A self-authored scene. Each worker writes its own PID and request so tests can observe
// the server boundary without ever looking up (or terminating) a process from a registry.
internal sealed class MeshLoader(string root) : ISceneLoader
{
    public IScene Load(OpenRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        File.WriteAllText(Path.Combine(root, "worker"), Environment.ProcessId.ToString());
        File.WriteAllText(Path.Combine(root, "request"), JsonSerializer.Serialize(request));
        if (File.Exists(Path.Combine(root, "missing-model")))
            throw new ViewerException(new("model_not_found", $"Missing {request.Input}", Path: request.Input, Stage: "load"));
        return new MeshScene(root, request, File.Exists(Path.Combine(root, "partial")));
    }
}

internal sealed class MeshScene(string root, OpenRequest request, bool partial) : IScene
{
    private static readonly Availability Yes = new(true);
    private static readonly Availability Missing = new(false, "missing_dependency", "demo01.mdl");
    private static readonly Availability TextureMissing = new(false, "missing_dependency", "demoT.mdl");
    private static readonly Choice[] Skins = [new(0, "red", Yes), new(1, "green", Yes)];
    private static readonly BodyGroup[] Groups =
    [
        new(new(0, "hat", Yes), [new(0, "none", Yes), new(1, "cap", Yes)]),
        new(new(1, "tool", Yes), [new(0, "none", Yes), new(1, "rod", Yes)])
    ];
    private readonly Sequence[] sequences =
    [
        new(new(0, "Idle_Missing", Missing), 2, 1, 10, .1, false),
        .. partial ? Array.Empty<Sequence>() : new Sequence[]
        {
            new(new(1, "Walk", Yes), 5, 4, 10, .4, true),
            new(new(2, "Idle_Static", Yes), 1, 0, 5, 0, false),
            new(new(3, "Twin", Yes), 3, 2, 4, .5, false),
            new(new(4, "Twin", Yes), 3, 2, 4, .5, false),
            new(new(5, null, Yes), 3, 2, 4, .5, false)
        }
    ];

    public ModelInfo Info { get; } = new(request,
        new(request.Profile, null, "goldsrc", root, request.GameDir, root),
        new(Path.Combine(root, "model.mdl")), 10, "goldsrc", "goldsrc-managed", "hl25",
        [new("demo01.mdl", null, "missing_dependency"), .. partial ? new Dependency[]
            { new("demoT.mdl", null, "missing_dependency") } : []],
        [new("missing_dependency", "Sequence group missing", Path: "demo01.mdl"), .. partial ? new Warning[]
            { new("missing_dependency", "Texture missing", Path: "demoT.mdl") } : []]);

    public ModelState Initial { get; } = new(partial ? null : 1, partial ? null : 0, partial ? null : 0,
        null, new Dictionary<int, int> { [0] = 0, [1] = 0 }, partial ? "untextured" : "textured", []);

    public Catalog Describe(ModelState state) => new(sequences, partial ? [] : Skins, Groups, [],
        new Dictionary<string, Feature>
        {
            ["sequence"] = new(partial ? Missing : Yes),
            ["frame"] = partial ? new(Missing) : new(Yes, Min: 0, Max: sequences[state.Sequence!.Value].MaxFrame),
            ["skin"] = partial ? new(TextureMissing) : new(Yes, Min: 0, Max: 1),
            ["bodygroup"] = new(Yes),
            ["textured"] = new(partial ? TextureMissing : Yes),
            ["mode"] = new(Yes, partial ? ["untextured", "wireframe"] : ["textured", "wireframe"],
                Default: JsonSerializer.SerializeToElement(Initial.Mode)),
            ["overlay"] = new(Yes, ["wireframe", "bones", "attachments", "hitboxes"]),
            ["flex"] = new(new(false, "model_missing")),
            ["lod"] = new(new(false, "backend_unsupported"))
        }, ["model", "bones", "sequences"]);

    public SceneFrame Evaluate(ModelState candidate, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        float offset = (float)(candidate.Frame ?? 0) * .15f;
        var matrix = Matrix4x4.CreateTranslation(0, offset, 0);
        var pose = new Pose([new(0, "root", null, matrix)], [new(0, "handle", 0, matrix)],
            [new(0, 0, "body", 0, new(-.2f), new(.2f))],
            candidate.Frame == 4 ? [new("pose_incomplete", "Missing IK")] : []);
        Vector4 color = candidate.Skin == 1 ? new(0, 1, 0, 1) : new(1, 0, 0, 1);
        Vertex Point(float y, float z) => new(new(0, y + offset, z), Vector3.UnitX,
            new(0, 1, 0, 1), new((y + 1) / 2, (z + 1) / 2), color);
        Vertex[] vertices = [Point(-1, -1), Point(1, -1), Point(-.25f, 1)];
        var material = new Material(0, "triangle", "UnlitGeneric", "unlit", BlendMode.Opaque,
            true, 0, Vector4.One, [], default, [], [], []);
        DrawMesh triangle = new(vertices, new int[] { 0, 1, 2 }, material);
        if (!File.Exists(Path.Combine(root, "material-fallbacks"))) return new(candidate, pose, [triangle], []);

        // The two skins use different materials with the same fallback reason.
        int skin = candidate.Skin!.Value;
        var fallback = material with
        {
            Index = 10 + skin, Name = Skins[skin].Name!, Shader = "Custom",
            Warnings = [new("material_fallback", "Unsupported shader")]
        };
        var colored = triangle with { Material = fallback };
        if (!File.Exists(Path.Combine(root, "frame-fallback"))) return new(candidate, pose, [colored], []);

        // An independent missing texture is reported by the frame, not the skin material.
        var missing = material with { Index = 20, Name = "trim", Missing = ["trim.vtf"] };
        return new(candidate, pose, [colored, triangle with { Material = missing }],
            [new("material_fallback", "Missing base texture", 1, "trim.vtf")]);
    }

    public Inspection Inspect(string section, SceneFrame frame, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return section switch
        {
            "model" => new(false, false, [new(null, null, Yes,
                JsonSerializer.SerializeToElement(new { vertices = frame.Meshes[0].Vertices.Length }))]),
            "sequences" => new(true, true, sequences.Select(s => new InspectRow(s.Item.Index, s.Item.Name,
                s.Item.Status, JsonSerializer.SerializeToElement(new { frameCount = s.FrameCount, maxFrame = s.MaxFrame,
                    fps = s.Fps, duration = s.Duration, looping = s.Looping }))).ToArray()),
            "bones" => new(true, true, frame.Pose.Bones.Select(b => new InspectRow(b.Index, b.Name, Yes,
                JsonSerializer.SerializeToElement(new { translationY = b.ToModel.M42 }))).ToArray()),
            _ => throw new ArgumentOutOfRangeException(nameof(section))
        };
    }

    public void Dispose() => File.WriteAllText(Path.Combine(root, "scene-disposed"), "");
}

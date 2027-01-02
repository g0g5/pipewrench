using System.Numerics;
using System.Text.Json;

namespace Pwmv.Core.Contracts;

internal sealed record Availability(bool Available, string? Reason = null, string? Path = null);

internal sealed record Choice(int Index, string? Name, Availability Status);

internal sealed record Sequence(Choice Item, int FrameCount, double MaxFrame,
    double Fps, double Duration, bool Looping);

internal sealed record BodyGroup(Choice Item, IReadOnlyList<Choice> Models);

internal sealed record Feature(Availability Status, IReadOnlyList<string>? Values = null,
    double? Min = null, double? Max = null, string? Unit = null, JsonElement? Default = null);

internal sealed record Catalog(IReadOnlyList<Sequence> Sequences, IReadOnlyList<Choice> Skins,
    IReadOnlyList<BodyGroup> BodyGroups, IReadOnlyList<Choice> Lods,
    IReadOnlyDictionary<string, Feature> Features, IReadOnlyList<string> Sections);

// Fields contains only section-specific properties and must outlive the source document.
internal sealed record InspectRow(int? Index, string? Name, Availability Status, JsonElement Fields);

internal sealed record Inspection(bool IsList, bool SupportsFilter, IReadOnlyList<InspectRow> Rows);

internal sealed record ModelState(int? Sequence, double? Frame, int? Skin, int? Lod,
    IReadOnlyDictionary<int, int> Bodygroups, string Mode, IReadOnlyList<string> Overlay);

internal sealed record Camera(Vector3 Target, double Distance, double Yaw, double Pitch,
    double Roll, double Fov = 60, string Projection = "perspective");

internal sealed record ViewState(ModelState Model, Camera Camera, uint Background = 0x30343B);

// Row vectors, model axes +X forward, +Y left, +Z up. Hitbox bounds are bone-local.
internal sealed record Bone(int Index, string Name, int? Parent, Matrix4x4 ToModel);

internal sealed record Attachment(int Index, string Name, int Bone, Matrix4x4 ToModel);

internal sealed record Hitbox(int Set, int Index, string? Name, int Bone, Vector3 Min, Vector3 Max);

internal sealed record Pose(IReadOnlyList<Bone> Bones, IReadOnlyList<Attachment> Attachments,
    IReadOnlyList<Hitbox> Hitboxes, IReadOnlyList<Warning> Warnings);

internal interface IPoseSampler
{
    IReadOnlyList<Sequence> Sequences(ModelState state);
    Pose Sample(ModelState state, CancellationToken token);
}

internal enum MeshOrder { DepthSorted, Submission }

internal sealed record SceneFrame(ModelState State, Pose Pose, IReadOnlyList<DrawMesh> Meshes,
    IReadOnlyList<Warning> Warnings)
{
    // Submission preserves mesh and triangle order, including interleaved transparent draws.
    public MeshOrder Order { get; init; } = MeshOrder.DepthSorted;
    public Lighting? DefaultLight { get; init; }
    // Textured shaders supply encoded RGB and blend in that space.
    public bool EncodedOutput { get; init; }
    public bool IntegerPixelCenters { get; init; }
}

internal interface IScene : IDisposable
{
    ModelInfo Info { get; }
    ModelState Initial { get; }
    Catalog Describe(ModelState state);

    // Candidate frames must not mutate any buffers retained by the committed frame.
    SceneFrame Evaluate(ModelState candidate, CancellationToken token);
    Inspection Inspect(string section, SceneFrame frame, CancellationToken token);
}

using System.Numerics;
using Pipewrench.Assets.Studio;
using Pwmv.Core.Commands;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.GoldSrc;

internal sealed class GoldSrcAdapter : IModelAdapter
{
    public bool Supports(int version) => version == 10;

    public IScene Create(ModelDocument model, IResourceSet resources, IModelReader reader, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!Supports(model.Info.Version) || model.Mdl is not SourceMdlFileData10 main)
            throw new ViewerException(new("unsupported_mdl_version", "Expected a GoldSrc v10 model.", Stage: "open"));
        return new GoldScene(model, main, resources, token);
    }
}

internal sealed partial class GoldScene : IScene
{
    // Effective light fitted to the six orthogonal normals in the HL25 room.
    private static readonly Lighting StudioLight = new(Enumerable.Repeat(new Vector3(.06f), 6).ToArray(),
        Vector3.UnitZ, new(.94f));
    private static readonly Availability Yes = new(true);
    private static readonly Availability Absent = new(false, "model_missing");
    private readonly IResourceSet resources;
    private readonly SourceMdlFileData10 main;
    private readonly SourceMdlFileData10? textures;
    private readonly Catalog catalog;
    private readonly Material[] materials;
    private readonly Availability textureStatus;

    public ModelInfo Info { get; }
    public ModelState Initial { get; }
    public Catalog Describe(ModelState state) => catalog;
    public void Dispose() => resources.Dispose();

    internal GoldScene(ModelDocument document, SourceMdlFileData10 main, IResourceSet resources, CancellationToken token)
    {
        this.main = main;
        this.resources = resources;
        ValidatePoseData(main);
        textures = main.textureCount > 0 ? main : document.TextureMdl as SourceMdlFileData10;
        var paths = StudioReader.GoldCompanions(resources.Root.VirtualPath, main).ToDictionary(x => x.Group, x => x.File);
        Availability Missing(int group) => new(false, "missing_dependency", paths[group]);
        textureStatus = textures == null ? Missing(0) : Yes;
        materials = (textures?.theTextures ?? []).Select((t, i) => Decode(t, i, token)).ToArray();

        var sequences = (main.theSequences ?? []).Select((s, i) =>
        {
            token.ThrowIfCancellationRequested();
            var status = s.groupIndex == 0 || document.SequenceGroups?.ContainsKey(s.groupIndex) == true
                ? Yes : Missing(s.groupIndex);
            var last = s.frameCount - 1;
            return new Sequence(new(i, s.theName, status), s.frameCount, last, s.fps,
                s.fps > 0 ? last / s.fps : 0, (s.flags & 1) != 0);
        }).ToArray();
        var skins = Enumerable.Range(0, textures?.skinFamilyCount ?? 0).Select(i => new Choice(i, null, Yes)).ToArray();
        var bodies = main.theBodyParts.Select((b, i) => new BodyGroup(new(i, b.theName, Yes),
            b.theModels.Select((m, j) => new Choice(j, m.theName, Yes)).ToArray())).ToArray();
        var features = new Dictionary<string, Feature>
        {
            ["lod"] = new(Absent),
            ["skin"] = new(textureStatus),
            ["mode.textured"] = new(textureStatus),
            ["overlay.attachments"] = new(main.attachmentCount > 0 ? Yes : Absent),
            ["overlay.hitboxes"] = new(main.hitboxCount > 0 ? Yes : Absent)
        };
        if (main.boneControllerCount == 0) features["controller"] = new(Absent);
        if (main.theSequences?.Any(s => s.blendCount > 1) != true) features["blend"] = new(Absent);
        catalog = new(sequences, skins, bodies, [], features,
            ["model", "sequences", "events", "skins", "bodygroups", "controllers", "bones",
             "attachments", "hitboxes", "materials", "textures"]);

        int? first = sequences.FirstOrDefault(s => s.Item.Status.Available)?.Item.Index;
        Initial = new(first, first.HasValue ? 0 : null, textures == null ? null : 0, null,
            InitialBodygroups(), textures == null ? "untextured" : "textured", []);
        var effects = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (textureStatus.Path != null) effects[textureStatus.Path] = "Untextured preview. Skins and textures unavailable.";
        foreach (var sequence in sequences)
            if (sequence.Item.Status.Path is string path)
                effects[path] = first.HasValue ? "Sequences in this group are unavailable." : "Static pose. No playable sequences.";
        Info = document.Info with
        {
            Warnings = document.Info.Warnings.Select(w => w.Path != null && effects.TryGetValue(w.Path, out var effect)
                ? w with { Message = $"{w.Message} {effect}" } : w).ToArray()
        };
    }

    private IReadOnlyDictionary<int, int> InitialBodygroups()
    {
        var groups = Bodygroups(0);
        // Some gib sets start with an empty template. Fit needs at least one
        // visible part on open. Keep every blank choice selectable afterwards.
        if (main.theBodyParts.Any(p => p.theModels[0].meshCount > 0)) return groups;
        for (int i = 0; i < main.bodyPartCount; i++)
        {
            int first = main.theBodyParts[i].theModels.FindIndex(m => m.meshCount > 0);
            if (first < 0) continue;
            groups[i] = first;
            break;
        }
        return groups;
    }

    // Entity body is a packed number. The CLI keeps each group separately.
    internal Dictionary<int, int> Bodygroups(int body) => main.theBodyParts
        .Select((part, i) => (i, model: body / part.@base % part.modelCount)).ToDictionary(x => x.i, x => x.model);

    public SceneFrame Evaluate(ModelState candidate, CancellationToken token) => Evaluate(candidate, 0, 0, token);

    internal SceneFrame Evaluate(ModelState state, byte blend0, byte blend1, CancellationToken token) =>
        Evaluate(state, blend0, blend1, [], token);

    internal SceneFrame Evaluate(ModelState state, byte blend0, byte blend1, ReadOnlySpan<byte> controls,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        Validate(state);
        var pose = Sample(state, blend0, blend1, controls, token);
        return new(state, pose, Draw(state, pose, token), [])
        {
            Order = MeshOrder.Submission,
            EncodedOutput = true,
            DefaultLight = StudioLight
        };
    }

    private void Validate(ModelState state)
    {
        static void CheckIndex(string field, int index, int count)
        {
            if ((uint)index >= count)
                throw Check.Invalid(field, $"Unknown {field} '{index}'. Use an exact name or index in 0..{count - 1}.",
                    0, count - 1);
        }

        // Direct callers bypass command parsing. Keep known viewer extensions
        // distinct from unknown values and from data missing on this model.
        if (state.Lod.HasValue) Check.Require("lod", catalog.Features["lod"].Status);
        switch (state.Mode)
        {
            case "textured": Check.Require("mode textured", textureStatus); break;
            case "untextured" or "wireframe": break;
            case "smooth" or "flat" or "weights" or "uv" or "texture":
                Check.Require($"mode {state.Mode}", Capabilities.Unsupported);
                break;
            default: throw Check.Invalid("mode", $"Unknown mode value: {state.Mode}.");
        }
        if (state.Overlay.Count > 1 && (state.Overlay.Contains("none") || state.Overlay.Distinct().Count() != state.Overlay.Count))
            throw Check.Invalid("overlay", "Use unique overlays or 'none' alone.");
        foreach (var overlay in state.Overlay)
        {
            var status = overlay switch
            {
                "wireframe" or "bones" => Yes,
                "attachments" or "hitboxes" => catalog.Features[$"overlay.{overlay}"].Status,
                "bounds" or "axes" or "normals" or "controllers" or "origin" or "eye-position" or "clip-box"
                    or "tangents" or "illum-position" or "physics" or "constraints" or "crosshair" or "safe-frame"
                    => Capabilities.Unsupported,
                _ => throw Check.Invalid("overlay", $"Unknown overlay value: {overlay}.")
            };
            Check.Require($"overlay {overlay}", status);
        }
        if (state.Skin != null) Check.Require("skin", textureStatus);
        if (textures != null) CheckIndex("skin", state.Skin ?? -1, catalog.Skins.Count);
        foreach (var (group, model) in state.Bodygroups)
        {
            CheckIndex("bodygroup", group, catalog.BodyGroups.Count);
            CheckIndex("bodygroup", model, catalog.BodyGroups[group].Models.Count);
        }
        if (state.Sequence is int index)
        {
            if (Initial.Sequence == null) Check.Require("sequence", catalog.Sequences.FirstOrDefault()?.Item.Status ?? Absent);
            CheckIndex("sequence", index, catalog.Sequences.Count);
            var sequence = catalog.Sequences[index];
            Check.Require("sequence", sequence.Item.Status);
            if (state.Frame is not double frame || !double.IsFinite(frame)) throw Check.Invalid("frame");
            Settings.Frame(frame, sequence.MaxFrame);
        }
        else if (state.Frame != null || Initial.Sequence != null)
        {
            if (Initial.Sequence == null) Check.Require("frame", catalog.Sequences.FirstOrDefault()?.Item.Status ?? Absent);
            throw Check.Invalid("sequence", "A frame requires a sequence.");
        }
    }

    private static Vector3 Vector(SourceVector v) => new((float)v.x, (float)v.y, (float)v.z);
    private static ViewerException Invalid(string message) => new(new("invalid_model", message, Stage: "open"));
}

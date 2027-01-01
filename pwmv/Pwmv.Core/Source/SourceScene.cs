using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Source;

internal sealed partial class SourceScene : IScene
{
    private static readonly Availability Available = new(true);
    private static readonly Availability Missing = new(false, "model_missing");
    private static readonly Availability Unsupported = new(false, "backend_unsupported");
    private static readonly string[] Sections = ["model", "sequences", "events", "skins", "bodygroups", "lods",
        "bones", "attachments", "hitboxes", "controllers", "poses", "flexes", "materials", "textures"];

    private readonly IResourceSet resources;
    private readonly SourceLibrary library;
    private readonly SourceMdlFileData49 mdl;
    private readonly SourceGeometry geometry;
    private readonly ISourcePoseSampler sampler;
    private readonly ISourceMaterials materials;
    private readonly BodyGroup[] groups;
    private readonly Choice[] skins;
    private readonly Choice[] lods;
    private readonly Dictionary<string, Feature> features;
    private bool disposed;

    public ModelInfo Info { get; }
    public ModelState Initial { get; }

    internal SourceScene(IResourceSet resources, ModelInfo info, SourceLibrary library, SourceGeometry geometry,
        ISourcePoseSampler sampler, ISourceMaterials materials)
    {
        this.resources = resources;
        Info = info;
        this.library = library;
        mdl = library.Root;
        this.geometry = geometry;
        this.sampler = sampler;
        this.materials = materials;
        groups = mdl.theBodyParts.Select((part, i) => new BodyGroup(new(i, part.theName, Available),
            part.theModels.Select((body, j) => new Choice(j, Text(body.name), Available)).ToArray())).ToArray();
        skins = mdl.theSkinFamilies.Select((_, i) => new Choice(i, null, Available)).ToArray();
        lods = geometry.Levels.Select((level, i) => new Choice(i, null,
            level.Meshes.Count == 0 ? Missing : Available)).ToArray();
        List<string> overlays = ["wireframe", "bones"];
        if (mdl.theAttachments is { Count: > 0 }) overlays.Add("attachments");
        if (mdl.theHitboxSets?.Any(s => s.hitboxCount > 0) == true) overlays.Add("hitboxes");
        features = new(sampler.Features)
        {
            ["mode"] = new(Available, ["textured", "wireframe"]),
            ["overlay"] = new(Available, overlays),
            ["controller"] = new(mdl.boneControllerCount == 0 ? Missing : Unsupported),
            ["pose"] = new(library.Parameters.Count == 0 ? Missing : Unsupported),
            ["blend"] = new(library.Clips.Any(c => c.Sequence.blendCount > 1) ? Unsupported : Missing),
            ["flex"] = new(mdl.flexControllerCount == 0 ? Missing : Unsupported),
            ["fixedTimeMaterialProxies"] = new(Available),
            ["entityMaterialProxies"] = new(Unsupported)
        };
        if (library.Clips.Count == 0 && library.MissingInclude is { } path)
            features["sequence"] = new(new(false, "missing_dependency", path));
        var bodygroups = groups.ToDictionary(g => g.Item.Index, _ => 0);
        ModelState initial = new(null, null, 0, 0, bodygroups, "textured", []);
        var first = sampler.Sequences(initial).FirstOrDefault(s => s.Item.Status.Available);
        Initial = first == null ? initial : initial with { Sequence = first.Item.Index, Frame = 0 };
    }

    private static string Text(char[] text)
    {
        int end = Array.IndexOf(text, '\0');
        return new(text, 0, end < 0 ? text.Length : end);
    }

    public Catalog Describe(ModelState state) => new(sampler.Sequences(state), skins, groups, lods, features, Sections);

    public SceneFrame Evaluate(ModelState candidate, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        token.ThrowIfCancellationRequested();
        Validate(candidate);
        var pose = sampler.Sample(candidate, token);
        var meshes = geometry.Draw(candidate, pose, materials, token);
        var warnings = meshes.Select(mesh => mesh.Material).DistinctBy(m => m.Index)
            .SelectMany(m => m.Warnings.DistinctBy(w => (w.Code, w.Message, w.Path)))
            .GroupBy(w => (w.Code, w.Message, w.Path))
            .Select(group => group.First() with { Count = group.Count() }).ToArray();
        return new(candidate, pose, meshes, warnings) { IntegerPixelCenters = true };
    }

    private void Validate(ModelState state)
    {
        static void ValidateIndex(string field, int? index, int count)
        {
            if (index == null || (uint)index.Value >= count)
                throw new ViewerException(new("invalid_argument", $"Expected {field} in 0..{count - 1}.",
                    2, field, Min: 0, Max: count - 1));
        }

        static void Require(string field, Availability status)
        {
            if (!status.Available)
                throw new ViewerException(new(status.Reason == "missing_dependency" ? status.Reason : "unsupported_feature",
                    $"Unavailable {field}.", Field: field, Reason: status.Reason, Path: status.Path));
        }

        ValidateIndex("skin", state.Skin, skins.Length);
        ValidateIndex("lod", state.Lod, lods.Length);
        Require("lod", lods[state.Lod!.Value].Status);
        if (state.Bodygroups.Count != groups.Length)
            throw new ViewerException(new("invalid_argument", "Expected one model per body group.", 2, "bodygroup"));
        foreach (var (group, value) in state.Bodygroups)
        {
            ValidateIndex("bodygroup", group, groups.Length);
            ValidateIndex("bodygroup", value, groups[group].Models.Count);
        }

        void ValidateOption(string field, string option)
        {
            if (features[field].Values!.Contains(option)) return;
            // Keep direct scene calls consistent with the CLI's distinction between
            // unavailable data, known extensions and unrecognized option names.
            var status = (field, option) switch
            {
                ("mode", "untextured") or ("overlay", "attachments" or "hitboxes") => Missing,
                ("mode", "smooth" or "flat" or "weights" or "uv" or "texture") => Unsupported,
                ("overlay", "bounds" or "axes" or "normals" or "controllers" or "origin" or "eye-position" or
                    "clip-box" or "tangents" or "illum-position" or "physics" or "constraints" or "crosshair" or
                    "safe-frame") => Unsupported,
                _ => throw new ViewerException(new("invalid_argument", $"Unknown {field} value: {option}.", 2, field))
            };
            Require($"{field} {option}", status);
        }

        ValidateOption("mode", state.Mode);
        // ModelState contains the normalized overlay list. CLI 'none' is represented by [].
        if (state.Overlay.Contains("none") || state.Overlay.Distinct().Count() != state.Overlay.Count)
            throw new ViewerException(new("invalid_argument", "Expected unique overlay names.", 2, "overlay"));
        foreach (string overlay in state.Overlay) ValidateOption("overlay", overlay);

        var sequences = sampler.Sequences(state);
        if (Initial.Sequence == null)
        {
            if (state.Sequence == null && state.Frame == null) return;
            var status = features.GetValueOrDefault("sequence")?.Status ?? sequences.FirstOrDefault()?.Item.Status ?? Missing;
            Require(state.Sequence == null ? "frame" : "sequence", status);
        }
        ValidateIndex("sequence", state.Sequence, sequences.Count);
        var sequence = sequences[state.Sequence!.Value];
        Require("sequence", sequence.Item.Status);
        if (state.Frame is not { } frame || !double.IsFinite(frame) || frame < 0 || frame > sequence.MaxFrame)
            throw new ViewerException(new("frame_out_of_range", $"Expected frame in 0..{sequence.MaxFrame}.",
                2, "frame", Min: 0, Max: sequence.MaxFrame));
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        resources.Dispose();
    }
}

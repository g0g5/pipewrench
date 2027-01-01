using System.Numerics;
using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;
using static Pipewrench.Assets.Studio.SourceMdlAnimationDesc49;

namespace Pwmv.Core.Source;

internal sealed partial class SourceAdapter
{
    private static ISourcePoseSampler CreatePoseSampler(SourceLibrary library) => new SourcePoseSampler(library);
}

internal interface ISourcePoseSampler : IPoseSampler
{
    IReadOnlyDictionary<string, Feature> Features { get; }
}

internal sealed class SourcePoseSampler : ISourcePoseSampler
{
    private readonly SourceLibrary library;
    private readonly Sequence[] sequences;
    private readonly SourceBlend[][] blends;
    private readonly Hitbox[] hitboxes;
    private readonly bool procedural;
    private readonly bool autoplay;
    public IReadOnlyDictionary<string, Feature> Features { get; }

    internal SourcePoseSampler(SourceLibrary library)
    {
        this.library = library;
        var mdl = library.Root;
        procedural = mdl.theBones.Any(b => b.proceduralRuleType != 0);
        autoplay = library.Clips.Any(c => (c.Sequence.flags & STUDIO_AUTOPLAY) != 0);
        var unsupported = new Feature(new(false, "backend_unsupported"));
        Features = new Dictionary<string, Feature>
        {
            ["autoLayers"] = unsupported, ["ik"] = unsupported, ["proceduralBones"] = unsupported,
            ["autoplay"] = unsupported, ["localHierarchy"] = unsupported, ["worldSpaceBlend"] = unsupported,
            ["cyclePose"] = unsupported, ["realTime"] = unsupported
        };
        hitboxes = (mdl.theHitboxSets ?? []).SelectMany((set, index) =>
            (set.theHitboxes ?? []).Select((box, i) => new Hitbox(index, i, box.theName, box.boneIndex,
                LocalTransform.Vector(box.boundingBoxMin), LocalTransform.Vector(box.boundingBoxMax)))).ToArray();
        sequences = new Sequence[library.Clips.Count];
        blends = new SourceBlend[sequences.Length][];
        for (int i = 0; i < sequences.Length; i++)
        {
            var clip = library.Clips[i];
            blends[i] = SourceBlend.Defaults(clip);
            var status = Status(clip, blends[i]);
            sequences[i] = SourceBlend.Describe(new(i, clip.Sequence.theName, status), clip.Sequence, blends[i]);
        }
    }

    private Availability Status(SourceClip clip, SourceBlend[] choices)
    {
        if ((clip.Sequence.flags & STUDIO_OVERRIDE) != 0 || choices.Length == 0)
            return library.MissingInclude is { } path ? new(false, "missing_dependency", path) :
                new(false, "backend_unsupported");
        if (clip.Group.Document.Ani == null && choices.Any(c => External(c.Animation)))
        {
            var ani = clip.Group.Document.Info.Dependencies.FirstOrDefault(d =>
                d.Path.EndsWith(".ani", StringComparison.OrdinalIgnoreCase));
            return new(false, "missing_dependency", ani?.Path ?? clip.Group.Mdl.theAnimBlockRelativePathFileName);
        }
        return new(true);
    }

    private static bool External(SourceMdlAnimationDesc49 anim) =>
        (anim.flags & STUDIO_ALLZEROS) == 0 && (anim.theSections is { Count: > 0 } sections
            ? sections.Any(s => s.animBlock > 0) : anim.animBlock > 0);

    public IReadOnlyList<Sequence> Sequences(ModelState state) => sequences;

    public Pose Sample(ModelState state, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var mdl = library.Root;
        var locals = mdl.theBones.Select(LocalTransform.Bind).ToArray();
        List<string> skipped = [];
        if (procedural) skipped.Add("proceduralBones");
        if (autoplay) skipped.Add("autoplay");
        if (mdl.boneControllerCount > 0) skipped.Add("controller");
        if (state.Sequence is int index)
        {
            var clip = library.Clips[index];
            var desc = clip.Sequence;
            var choices = blends[index];
            var end = sequences[index].MaxFrame;
            double cycle = end > 0 ? state.Frame!.Value / end : 0;
            Apply(clip, choices, cycle, locals, token);
            if (desc.autoLayerCount > 0) skipped.Add("autoLayers");
            if (desc.ikLockCount > 0 || desc.ikRuleCount > 0 || choices.Any(c => c.Animation.ikRuleCount > 0))
                skipped.Add("ik");
            if (choices.Any(c => c.Animation.localHierarchyCount > 0)) skipped.Add("localHierarchy");
            if ((desc.flags & STUDIO_WORLD) != 0) skipped.Add("worldSpaceBlend");
            if ((desc.flags & STUDIO_CYCLEPOSE) != 0) skipped.Add("cyclePose");
            if ((desc.flags & STUDIO_REALTIME) != 0) skipped.Add("realTime");
        }
        Warning[] warnings = skipped.Count == 0 ? [] :
            [new("pose_incomplete", $"Pose omits {string.Join(", ", skipped)}.")];
        return Compose(mdl, locals, hitboxes, warnings);
    }

    private static void Apply(SourceClip clip, SourceBlend[] choices, double cycle, LocalTransform[] locals,
        CancellationToken token)
    {
        var desc = clip.Sequence;
        double total = 0;
        LocalTransform[]? mixed = null;
        foreach (var choice in choices)
        {
            token.ThrowIfCancellationRequested();
            var keys = SourceAnimation.Sample(clip.Group.Mdl, choice.Animation, cycle);
            total += choice.Weight;
            if (mixed == null) mixed = keys;
            else
                for (int i = 0; i < keys.Length; i++)
                    mixed[i] = LocalTransform.Mix(mixed[i], keys[i], (float)(choice.Weight / total));
        }

        for (int i = 0; i < clip.Group.Bones.Length; i++)
        {
            int target = clip.Group.Bones[i];
            if (target < 0) continue;
            var rest = locals[target];
            float weight = (float)(desc.theBoneWeights?[i] ?? 1);
            if (weight <= 0) continue;
            var key = mixed![i];
            if ((desc.flags & STUDIO_DELTA) != 0)
                key = new(rest.Position + key.Position, (desc.flags & STUDIO_POST) != 0
                    ? rest.Rotation * key.Rotation : key.Rotation * rest.Rotation);
            locals[target] = weight >= 1 ? key : LocalTransform.Mix(rest, key, weight);
        }
    }

    internal static Pose Compose(SourceMdlFileData49 mdl, LocalTransform[] locals, Hitbox[] hitboxes,
        IReadOnlyList<Warning> warnings)
    {
        var bones = new Bone[locals.Length];
        for (int i = 0; i < bones.Length; i++)
        {
            var source = mdl.theBones[i];
            var matrix = Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(locals[i].Rotation));
            matrix.Translation = locals[i].Position;
            int parent = source.parentBoneIndex;
            if (parent >= 0) matrix *= bones[parent].ToModel;
            if (!float.IsFinite(matrix.Translation.LengthSquared()) || !float.IsFinite(matrix.GetDeterminant()))
                throw SourceAdapter.Invalid("Invalid bone transform.");
            bones[i] = new(i, source.theName, parent >= 0 ? parent : null, matrix);
        }
        var attachments = (mdl.theAttachments ?? []).Select((a, i) =>
        {
            Matrix4x4 local = new(a.localM11, a.localM21, a.localM31, 0,
                a.localM12, a.localM22, a.localM32, 0,
                a.localM13, a.localM23, a.localM33, 0,
                a.localM14, a.localM24, a.localM34, 1);
            var matrix = local * bones[a.localBoneIndex].ToModel;
            if ((a.flags & 0x10000) != 0) matrix = Matrix4x4.CreateTranslation(matrix.Translation);
            return new Attachment(i, a.theName, a.localBoneIndex, matrix);
        }).ToArray();
        return new(bones, attachments, hitboxes, warnings);
    }
}

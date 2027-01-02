using System.Numerics;
using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;
using static Pipewrench.Assets.Studio.SourceMdlAnimationDesc49;
using static Pipewrench.Assets.Studio.SourceMdlAutoLayer;

namespace Pwmv.Core.Source;

internal sealed partial class SourceAdapter
{
    private static ISourcePoseSampler CreatePoseSampler(SourceLibrary library) => new SourcePoseSampler(library);
}

internal interface ISourcePoseSampler : IPoseSampler
{
    IReadOnlyDictionary<string, Feature> Features { get; }
    ISourcePoseSampler WithInputs(IReadOnlyDictionary<string, float> poseValues, float groundOffsetZ);
}

internal sealed class SourcePoseSampler : ISourcePoseSampler
{
    private readonly SourceLibrary library;
    private readonly SourceParameters parameters;
    private readonly float groundOffsetZ;
    private readonly bool externalIk;
    private readonly Sequence[] sequences;
    private readonly SourceBlend[][] blends, timing;
    private readonly Hitbox[] hitboxes;
    private readonly int[] autoplay;

    public IReadOnlyDictionary<string, Feature> Features { get; }

    internal SourcePoseSampler(SourceLibrary library, IReadOnlyDictionary<string, float>? inputs = null,
        float groundOffsetZ = 0, bool externalIk = true)
    {
        this.library = library;
        this.groundOffsetZ = groundOffsetZ;
        this.externalIk = externalIk;
        parameters = new(library, inputs);
        var mdl = library.Root;
        var available = new Feature(new(true));
        Features = new Dictionary<string, Feature>
        {
            ["autoLayers"] = available, ["ik"] = available, ["proceduralBones"] = available,
            ["autoplay"] = available, ["localHierarchy"] = available, ["worldSpaceBlend"] = available,
            ["cyclePose"] = available, ["realTime"] = available, ["jiggleBones"] = new(new(false, "backend_unsupported"))
        };
        hitboxes = (mdl.theHitboxSets ?? []).SelectMany((set, index) =>
            (set.theHitboxes ?? []).Select((box, i) => new Hitbox(index, i, box.theName, box.boneIndex,
                LocalTransform.Vector(box.boundingBoxMin), LocalTransform.Vector(box.boundingBoxMax)))).ToArray();
        sequences = new Sequence[library.Clips.Count];
        blends = new SourceBlend[sequences.Length][];
        timing = new SourceBlend[sequences.Length][];
        for (int i = 0; i < sequences.Length; i++)
        {
            var clip = library.Clips[i];
            blends[i] = SourceBlend.Select(clip, parameters, true);
            timing[i] = SourceBlend.Select(clip, parameters, false);
            var status = Status(clip, blends[i]);
            sequences[i] = SourceBlend.Describe(new(i, clip.Sequence.theName, status), clip.Sequence, timing[i]);
        }
        autoplay = Enumerable.Range(0, sequences.Length)
            .Where(i => (library.Clips[i].Sequence.flags & STUDIO_AUTOPLAY) != 0).ToArray();
    }

    public ISourcePoseSampler WithInputs(IReadOnlyDictionary<string, float> poseValues, float groundOffsetZ)
    {
        if (!float.IsFinite(groundOffsetZ) || poseValues.Values.Any(v => !float.IsFinite(v)))
            throw new ArgumentException("Pose inputs must be finite.");
        return new SourcePoseSampler(library, poseValues, groundOffsetZ, externalIk);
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
        var frame = new Evaluation(this, token);
        if (state.Sequence is int index)
        {
            frame.Sequence(index, state.Frame!.Value);
            frame.Autoplay();
            frame.Solve();
        }
        return Compose(library, frame.Locals, hitboxes, frame.Warnings);
    }

    // One evaluation owns all mutable state, including lock snapshots. Seeking,
    // rendering a sheet and using a controlled sampler cannot advance one another.
    internal sealed class Evaluation(SourcePoseSampler sampler, CancellationToken token)
    {
        private readonly SourceLibrary library = sampler.library;
        private readonly HashSet<int> stack = [];
        private int visits;
        private double seconds;
        internal LocalTransform[] Locals { get; } = sampler.library.Root.theBones.Select(LocalTransform.Bind).ToArray();
        private readonly SourceIk ik = new(sampler.library);
        internal List<Warning> Warnings { get; } = [];

        internal void Sequence(int index, double frame)
        {
            var sequence = sampler.sequences[index];
            double cycle = sequence.MaxFrame == 0 ? 0 : frame / sequence.MaxFrame;
            seconds = cycle * sequence.Duration;
            // Studio hosts can omit the external target context. Locks
            // declared by a sequence still run in either mode.
            Apply(Locals, index, cycle, 1, sampler.externalIk ? ik : null);
        }

        internal void Autoplay()
        {
            var locks = sampler.externalIk ? ik.Capture(Locals, library.AutoplayLocks, autoplay: true) : null;
            foreach (int i in sampler.autoplay)
                Apply(Locals, i, Phase(i), 1, null);
            ik.Restore(Locals, locks);
            // Encoded controller inputs all default to zero (also MP's
            // fallback for an out-of-range inputfield).
            foreach (var c in library.Root.theBoneControllers ?? [])
            {
                if (c.boneIndex < 0) continue;
                ref var joint = ref Locals[c.boneIndex];
                int type = c.type & 0x7fff;
                var axis = type switch
                {
                    1 or 8 => Vector3.UnitX,
                    2 or 16 => Vector3.UnitY,
                    4 or 32 => Vector3.UnitZ,
                    _ => Vector3.Zero
                };
                if (axis == Vector3.Zero) continue;
                float start = (float)c.startBlah;
                joint = type < 8 ? joint with { Position = joint.Position + axis * start } :
                    joint with { Rotation = Quaternion.CreateFromAxisAngle(axis, start * MathF.PI / 180) * joint.Rotation };
            }
        }

        internal void Solve()
        {
            if (sampler.externalIk) ik.Solve(Locals, sampler.groundOffsetZ);
        }

        private double Phase(int i)
        {
            double duration = sampler.sequences[i].Duration;
            return duration > 0 ? seconds / duration % 1 : 0;
        }

        private void Apply(LocalTransform[] output, int index, double cycle, float weight, SourceIk? dependencies)
        {
            token.ThrowIfCancellationRequested();
            if (weight <= 0) return;
            if (++visits > 16384 || stack.Count >= 128 || !stack.Add(index))
                throw SourceAdapter.Invalid("Recursive or excessively nested sequence layers.");
            var clip = library.Clips[index];
            var d = clip.Sequence;
            var status = sampler.sequences[index].Item.Status;
            if (!status.Available)
            {
                string effect = (d.flags & STUDIO_AUTOPLAY) != 0 ? "autoplay" : "autoLayers";
                Warnings.Add(new("pose_incomplete", $"Unavailable {effect} sequence {index} ({d.theName}).",
                    Path: status.Path));
                stack.Remove(index);
                return;
            }

            var locks = ik.Capture(output, d.theIkLocks);
            double phase = (d.flags & STUDIO_REALTIME) != 0 ? Phase(index) :
                (d.flags & STUDIO_CYCLEPOSE) != 0 ? sampler.parameters.Cycle(clip.Group.PoseIndex(d.cyclePoseIndex)) :
                Math.Clamp(cycle, 0, 1);
            var tracks = sampler.blends[index];
            if (tracks.Any(t => (t.Animation.flags & STUDIO_ALLZEROS) == 0))
            {
                var mixed = SourceMix.Sample(library.Root, clip, tracks, phase);
                if ((d.flags & STUDIO_LOCAL) != 0) Layers(mixed, true, 1);
                SourceMix.Accumulate(library.Root, clip, output, mixed, weight);
            }
            dependencies?.Add(clip, sampler.timing[index], (d.flags & STUDIO_REALTIME) != 0 ? phase : cycle, weight);
            Layers(output, false, weight);
            ik.Restore(output, locks);
            stack.Remove(index);

            void Layers(LocalTransform[] pose, bool local, float parentWeight)
            {
                foreach (var layer in d.theAutoLayers ?? [])
                {
                    int flags = layer.flags;
                    if (((flags & STUDIO_AL_LOCAL) != 0) != local) continue;
                    int child = clip.Group.Sequences[layer.sequenceIndex];
                    double start = layer.influenceStart, end = layer.influenceEnd;
                    float amount = parentWeight;
                    double clock = cycle;
                    if (start != end)
                    {
                        bool driven = !local && (flags & STUDIO_AL_POSE) != 0;
                        double value = driven ? sampler.parameters.Value(
                            library.Clips[child].Group.PoseIndex(layer.poseIndex)) : cycle;
                        float t = SourceAnimation.Envelope(value, start, layer.influencePeak, layer.influenceTail,
                            end, (flags & STUDIO_AL_SPLINE) != 0);
                        if (t <= 0) continue;
                        amount = parentWeight * t;
                        if ((flags & STUDIO_AL_XFADE) != 0 && value > layer.influenceTail)
                            amount /= 1 - parentWeight + amount;
                        else if ((flags & STUDIO_AL_NOBLEND) != 0)
                            amount = t;
                        if (!driven) clock = (cycle - start) / (end - start);
                    }
                    Apply(pose, child, clock, amount, dependencies);
                }
            }
        }
    }

    internal static Pose Compose(SourceLibrary library, LocalTransform[] locals, Hitbox[] hitboxes,
        List<Warning> warnings)
    {
        var mdl = library.Root;
        var world = SourceMix.World(mdl, locals);
        SourceProcedures.Apply(library, locals, world, warnings);
        var bones = new Bone[locals.Length];
        for (int i = 0; i < bones.Length; i++)
        {
            var source = mdl.theBones[i];
            var matrix = world[i];
            int parent = source.parentBoneIndex;
            if (!float.IsFinite(matrix.Translation.LengthSquared()) || !float.IsFinite(matrix.GetDeterminant()))
                throw SourceAdapter.Invalid("Invalid bone transform.");
            bones[i] = new(i, source.theName, parent >= 0 ? parent : null, matrix);
        }
        var attachments = library.Attachments.Select((item, i) =>
        {
            var (a, bone) = item;
            var matrix = AttachmentLocal(a) * world[bone];
            if ((a.flags & 0x10000) != 0) matrix = Matrix4x4.CreateTranslation(matrix.Translation);
            return new Attachment(i, a.theName, bone, matrix);
        }).ToArray();
        return new(bones, attachments, hitboxes, warnings);
    }

    internal static Matrix4x4 AttachmentLocal(SourceMdlAttachment a) => new(
        a.localM11, a.localM21, a.localM31, 0, a.localM12, a.localM22, a.localM32, 0,
        a.localM13, a.localM23, a.localM33, 0, a.localM14, a.localM24, a.localM34, 1);
}

using System.Numerics;
using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.GoldSrc;

internal sealed partial class GoldScene
{
    private readonly record struct Local(Vector3 Position, Quaternion Rotation)
    {
        internal static Local Mix(Local a, Local b, float weight) =>
            new(Vector3.Lerp(a.Position, b.Position, weight), Quaternion.Slerp(a.Rotation, b.Rotation, weight));
    }

    private static void ValidatePoseData(SourceMdlFileData10 model)
    {
        static void Check(SourceVector v)
        {
            if (!double.IsFinite(v.x) || !double.IsFinite(v.y) || !double.IsFinite(v.z))
                throw Invalid("Non-finite GoldSrc pose vector.");
        }

        Check(model.eyePosition);
        foreach (var b in model.theBones)
        {
            Check(b.position);
            Check(b.rotation);
            Check(b.positionScale);
            Check(b.rotationScale);
        }
        foreach (var a in model.theAttachments ?? [])
        {
            Check(a.attachmentPoint);
            foreach (var v in a.vectors) Check(v);
        }
        foreach (var h in model.theHitboxes ?? [])
        {
            Check(h.boundingBoxMin);
            Check(h.boundingBoxMax);
        }
        foreach (var c in model.theBoneControllers ?? [])
            if (!double.IsFinite(c.startAngleDegrees) || !double.IsFinite(c.endAngleDegrees))
                throw Invalid("Non-finite GoldSrc controller range.");
        foreach (var sequence in model.theSequences ?? [])
            for (int i = 0; i < 2; i++)
                if (sequence.blendType[i] != 0 &&
                    (!double.IsFinite(sequence.blendStart[i]) || !double.IsFinite(sequence.blendEnd[i])))
                    throw Invalid("Non-finite GoldSrc blend range.");
    }

    private static bool Rotary(SourceMdlBoneController10 c) => (c.type & 0x38) != 0;

    // The four entity channels start at a requested physical value of zero. The
    // mouth is a separate 0..64 input. RLOOP covers one turn in 256 steps.
    private static byte InitialControl(SourceMdlBoneController10 c)
    {
        double start = c.startAngleDegrees, end = c.endAngleDegrees;
        if (c.index == 4 || start == end) return 0;
        double zero = Rotary(c) ? Math.Round((start + end) / 720) * 360 : 0;
        return (byte)Math.Clamp((zero - start) * 255 / (end - start), 0, 255);
    }

    private static float Adjustment(SourceMdlBoneController10 c, byte input)
    {
        double value = c.startAngleDegrees;
        if ((c.type & 0x8000) != 0) value += input * (360.0 / 256);
        else
        {
            double fraction = c.index == 4 ? Math.Min(input / 64.0, 1) : input / 255.0;
            value += fraction * (c.endAngleDegrees - c.startAngleDegrees);
        }
        return (float)(Rotary(c) ? value * Math.PI / 180 : value);
    }

    private Pose Sample(ModelState state, byte blend0, byte blend1, ReadOnlySpan<byte> controls, CancellationToken token)
    {
        var sequence = state.Sequence is int index ? main.theSequences[index] : null;
        var adjustments = new float[main.boneControllerCount];
        for (int i = 0; i < adjustments.Length; i++)
        {
            var c = main.theBoneControllers[i];
            byte input = (uint)c.index < controls.Length ? controls[c.index] : InitialControl(c);
            adjustments[i] = Adjustment(c, input);
        }

        Bone[] bones = new Bone[main.boneCount];
        for (int i = 0; i < bones.Length; i++)
        {
            token.ThrowIfCancellationRequested();
            var bone = main.theBones[i];
            var position = Vector(bone.position);
            var rotation = Vector(bone.rotation);
            for (int axis = 0; axis < 6; axis++)
            {
                int controller = bone.boneControllerIndex[axis];
                if (controller < 0) continue;
                if (axis < 3) position[axis] += adjustments[controller];
                else rotation[axis - 3] += adjustments[controller];
            }

            Local local;
            if (sequence == null) local = new(position, Orient(rotation));
            else
            {
                Local Lane(int lane) => SampleLane(bone, sequence.theAnimations[lane * bones.Length + i],
                    position, rotation, state.Frame!.Value, sequence.frameCount);
                var a = Lane(0);
                // HL25 cycler uses only the first pair for nine-way sequences.
                local = sequence.blendCount > 1 ? Local.Mix(a, Lane(1), blend0 / 255f) : a;
                if (sequence.blendCount == 4)
                    local = Local.Mix(local, Local.Mix(Lane(2), Lane(3), blend0 / 255f), blend1 / 255f);
            }

            var translation = local.Position;
            if (sequence != null && sequence.motionbone == i)
                for (int axis = 0; axis < 3; axis++)
                    if ((sequence.motiontype & (1 << axis)) != 0) translation[axis] = 0;
            var transform = Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(local.Rotation));
            transform.Translation = translation;
            int parent = bone.parentBoneIndex;
            if (parent >= 0) transform *= bones[parent].ToModel;
            if (!float.IsFinite(transform.GetDeterminant())) throw Invalid($"Invalid transform for bone {i}.");
            bones[i] = new(i, bone.theName, parent < 0 ? null : parent, transform);
        }

        var attachments = (main.theAttachments ?? []).Select((a, i) =>
        {
            var local = Matrix4x4.Identity;
            var x = Vector(a.vectors[0]);
            var y = Vector(a.vectors[1]);
            var z = Vector(a.vectors[2]);
            // Many models only supply a point. Preserve the parent basis in that case.
            if (Math.Abs(Vector3.Dot(Vector3.Cross(x, y), z)) > 1e-6f)
            {
                local.X = new(x, 0);
                local.Y = new(y, 0);
                local.Z = new(z, 0);
            }
            local.Translation = Vector(a.attachmentPoint);
            return new Attachment(i, a.theName, a.boneIndex, local * bones[a.boneIndex].ToModel);
        }).ToArray();
        var boxes = (main.theHitboxes ?? []).Select((h, i) =>
            new Hitbox(0, i, null, h.boneIndex, Vector(h.boundingBoxMin), Vector(h.boundingBoxMax))).ToArray();
        return new(bones, attachments, boxes, []);
    }

    private static Quaternion Orient(Vector3 angles) =>
        Quaternion.CreateFromAxisAngle(Vector3.UnitZ, angles.Z) *
        Quaternion.CreateFromAxisAngle(Vector3.UnitY, angles.Y) *
        Quaternion.CreateFromAxisAngle(Vector3.UnitX, angles.X);

    private static Local SampleLane(SourceMdlBone10 bone, SourceMdlAnimation10 animation,
        Vector3 position, Vector3 rotation, double frame, int frameCount)
    {
        int first = (int)frame;
        float weight = (float)(frame - first);
        Span<float> a = stackalloc float[6], b = stackalloc float[6];
        for (int axis = 0; axis < 6; axis++)
        {
            if (animation.animationValueOffsets[axis] == 0) a[axis] = b[axis] = 0;
            else (a[axis], b[axis]) = Pair(animation.theAnimationValues[axis], first, first + 1 < frameCount);
        }
        Vector3 p = Vector3.Lerp(new(a), new(b), weight) * Vector(bone.positionScale) + position;
        var scale = Vector(bone.rotationScale);
        var q = Orient(rotation + new Vector3(a[3..]) * scale);
        var r = Orient(rotation + new Vector3(b[3..]) * scale);
        return new(p, Quaternion.Slerp(q, r, weight));
    }

    // StudioReader checked coverage and each valid/total pair before publishing
    // the group. Walk compressed data without allocating one value per frame.
    private static (float, float) Pair(List<SourceMdlAnimationValue10> words, int frame, bool hasNext)
    {
        int i = 0;
        while (i < words.Count)
        {
            var run = words[i++];
            if (frame < run.total)
            {
                short a = words[i + Math.Min(frame, run.valid - 1)].value;
                if (!hasNext) return (a, a);
                if (frame + 1 == run.total) return (a, words[i + run.valid + 1].value);
                return (a, words[i + Math.Min(frame + 1, run.valid - 1)].value);
            }
            frame -= run.total;
            i += run.valid;
        }
        throw Invalid("Animation channel ends before the requested frame.");
    }
}

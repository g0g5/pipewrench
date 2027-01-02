using System.Numerics;
using Pipewrench.Assets.Studio;
using static Pipewrench.Assets.Studio.SourceMdlAnimationDesc49;

namespace Pwmv.Core.Source;

internal readonly record struct LocalTransform(Vector3 Position, Quaternion Rotation)
{
    internal static readonly LocalTransform Identity = new(Vector3.Zero, Quaternion.Identity);

    internal static LocalTransform Bind(SourceMdlBone bone) =>
        new(Vector(bone.position), RotationOf(bone.quat));

    internal static LocalTransform Mix(LocalTransform a, LocalTransform b, float weight) =>
        new(Vector3.Lerp(a.Position, b.Position, weight), Quaternion.Slerp(a.Rotation, b.Rotation, weight));

    internal Matrix4x4 Matrix()
    {
        var matrix = Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(Rotation));
        matrix.Translation = Position;
        return matrix;
    }

    internal static LocalTransform Relative(Matrix4x4 world, Matrix4x4 parent)
    {
        var inverse = Matrix4x4.Transpose(parent);
        inverse.Translation = Vector3.Zero;
        var q = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(world * inverse));
        return new(Vector3.TransformNormal(world.Translation - parent.Translation, inverse), q);
    }

    internal static Quaternion Euler(Vector3 radians) =>
        Quaternion.CreateFromAxisAngle(Vector3.UnitZ, radians.Z) *
        Quaternion.CreateFromAxisAngle(Vector3.UnitY, radians.Y) *
        Quaternion.CreateFromAxisAngle(Vector3.UnitX, radians.X);

    internal static Vector3 Vector(SourceVector v) => new((float)v.x, (float)v.y, (float)v.z);

    internal static Quaternion RotationOf(SourceQuaternion q)
    {
        Quaternion value = new((float)q.x, (float)q.y, (float)q.z, (float)q.w);
        float length = value.LengthSquared();
        if (!float.IsFinite(length)) throw SourceAdapter.Invalid("Invalid bone rotation.");
        return length == 0 ? Quaternion.Identity : Quaternion.Normalize(value);
    }
}

internal static class SourceAnimation
{
    internal static LocalTransform[] Sample(SourceMdlFileData49 mdl, SourceMdlAnimationDesc49 anim, double cycle)
    {
        double frame = cycle * (anim.frameCount - 1);
        int start = (int)frame;
        var result = Key(mdl, anim, start);
        if (frame != start)
        {
            // RLE runs can extend one sample beyond the nominal section.
            // Use this duplicate for interpolation, keeping the independently
            // packed terminal sample for an exact seek to the final frame.
            var end = Key(mdl, anim, start + 1, interpolate: true);
            float t = (float)(frame - start);
            for (int i = 0; i < result.Length; i++)
                result[i] = new(Vector3.Lerp(result[i].Position, end[i].Position, t),
                    Quaternion.Lerp(result[i].Rotation, end[i].Rotation, t));
        }
        foreach (var h in anim.theLocalHierarchies ?? [])
            Reparent(mdl, result, h, anim.frameCount - 1, cycle);
        return result;
    }

    private static bool Overlap(List<SourceMdlAnimation> channels, int frame)
    {
        bool found = false;
        foreach (var c in channels)
            if (!Covers(c.thePosV) || !Covers(c.theRotV)) return false;
        return found;

        bool Covers(SourceMdlAnimationValuePointer? v) => v == null ||
            (Has(v.theAnimXValues) && Has(v.theAnimYValues) && Has(v.theAnimZValues));

        bool Has(List<SourceMdlAnimationValue>? data)
        {
            if (data is not { Count: > 0 }) return true;
            found = true;
            int samples = 0;
            for (int i = 0; i < data.Count; i += data[i].valid + 1)
                samples += data[i].total;
            return samples > frame;
        }
    }

    private static LocalTransform[] Key(SourceMdlFileData49 mdl, SourceMdlAnimationDesc49 anim, int frame,
        bool interpolate = false)
    {
        bool delta = (anim.flags & STUDIO_DELTA) != 0;
        var locals = new LocalTransform[mdl.boneCount];
        for (int i = 0; i < locals.Length; i++)
            locals[i] = delta ? LocalTransform.Identity : LocalTransform.Bind(mdl.theBones[i]);
        if ((anim.flags & STUDIO_ALLZEROS) != 0) return locals;

        int section = 0;
        if (anim.theSections is { Count: > 0 } sections)
        {
            bool terminal = frame == anim.frameCount - 1;
            section = terminal ? sections.Count - 1 : frame / anim.sectionFrameCount;
            int previous = interpolate ? (frame - 1) / anim.sectionFrameCount : section;
            int next = frame - previous * anim.sectionFrameCount;
            if (previous != section && ((anim.flags & STUDIO_FRAMEANIM) != 0
                ? anim.theSectionsOfFrameAnim[previous].theBoneFrameDataInfos?.Count > next
                : Overlap(anim.theSectionsOfAnimations[previous], next)))
            {
                section = previous;
                frame = next;
            }
            else frame = terminal ? 0 : frame % anim.sectionFrameCount;
        }
        if ((anim.flags & STUDIO_FRAMEANIM) != 0)
        {
            var data = anim.theSectionsOfFrameAnim[section];
            var samples = data.theBoneFrameDataInfos?[frame];
            for (int i = 0; i < locals.Length; i++)
                locals[i] = Frame(locals[i], data.theBoneConstantInfos?[i], samples?[i]);
        }
        else
        {
            foreach (var channel in anim.theSectionsOfAnimations[section])
            {
                int i = channel.boneIndex;
                locals[i] = Channel(mdl.theBones[i], channel, frame);
            }
        }
        return locals;
    }

    private static LocalTransform Frame(LocalTransform rest, BoneConstantInfo49? constant, BoneFrameDataInfo49? sample)
    {
        var full = sample?.theFullAnimPosition ?? constant?.theConstantPosition2;
        var packed = sample?.theAnimPosition ?? constant?.theConstantRawPos;
        var rotation = sample?.theAnimRotation ?? constant?.theConstantRawRot;
        var alternate = sample?.theAnimRotationUnknown ?? constant?.theConstantRotation2;
        var p = full != null ? LocalTransform.Vector(full) : packed != null ? Position(packed) : rest.Position;
        var q = rotation != null ? Packed(rotation.x, rotation.y, rotation.z, rotation.wneg) :
            alternate != null ? LocalTransform.RotationOf(alternate.quaternion) : rest.Rotation;
        return new(p, q);
    }

    private static LocalTransform Channel(SourceMdlBone bone, SourceMdlAnimation channel, int frame)
    {
        bool delta = (channel.flags & SourceMdlAnimation.STUDIO_ANIM_DELTA) != 0;
        var rest = delta ? LocalTransform.Identity : LocalTransform.Bind(bone);
        Vector3 p = rest.Position;
        if (channel.thePos != null)
            p = Position(channel.thePos);
        else if (channel.thePosV != null)
            p += Values(channel.thePosV, frame) * LocalTransform.Vector(bone.positionScale);

        Quaternion q = rest.Rotation;
        if (channel.theRot48bits is { } r)
            q = Packed(r.x, r.y, r.z, r.wneg);
        else if (channel.theRot64bits is { } wide)
            q = Packed(wide.x, wide.y, wide.z, wide.wneg);
        else if (channel.theRotV != null)
        {
            var angles = Values(channel.theRotV, frame) * LocalTransform.Vector(bone.rotationScale);
            if (!delta) angles += LocalTransform.Vector(bone.rotation);
            q = LocalTransform.Euler(angles);
        }
        if (!delta && (bone.flags & SourceMdlBone.BONE_FIXED_ALIGNMENT) != 0 &&
            Quaternion.Dot(q, LocalTransform.RotationOf(bone.qAlignment)) < 0)
            q = -q;
        return new(p, q);
    }

    internal static float Envelope(double phase, double start, double peak, double tail, double end,
        bool smooth)
    {
        if (phase < start || phase >= end) return 0;
        double t = phase < peak ? (phase - start) / (peak - start) :
            phase > tail ? (end - phase) / (end - tail) : 1;
        return (float)(smooth ? t * t * (3 - 2 * t) : t);
    }

    internal static LocalTransform Correction(SourceMdlCompressedIkError data, double frame)
    {
        frame = Math.Max(0, frame);
        int k = (int)frame;
        float t = (float)(frame - k);
        LocalTransform At(int index)
        {
            float Value(int axis) => (float)(Axis(data.theAnimValues[axis], index) * data.scale[axis]);
            return new(new(Value(0), Value(1), Value(2)), LocalTransform.Euler(new(Value(3), Value(4), Value(5))));
        }
        var a = At(k);
        if (t <= .0001f) return a;
        var b = At(k + 1);
        return new(Vector3.Lerp(a.Position, b.Position, t), Quaternion.Lerp(a.Rotation, b.Rotation, t));
    }

    private static void Reparent(SourceMdlFileData49 mdl, LocalTransform[] locals, SourceMdlLocalHierarchy h,
        int last, double cycle)
    {
        if (h.endInfluence > 1 && cycle < h.startInfluence) cycle++;
        float t = h.tailInfluence - h.peakInfluence >= 1 ? 1 :
            Envelope(cycle, h.startInfluence, h.peakInfluence, h.tailInfluence, h.endInfluence, true);
        if (t <= 0 || h.theLocalAnims is not { Count: > 0 }) return;

        Matrix4x4 World(int i)
        {
            var matrix = Matrix4x4.Identity;
            for (; i >= 0; i = mdl.theBones[i].parentBoneIndex) matrix *= locals[i].Matrix();
            return matrix;
        }
        double length = Math.Max(0, Math.Round(last * (h.endInfluence - h.startInfluence)));
        var key = Correction(h.theLocalAnims[0], Math.Clamp(cycle * last - h.startFrameIndex, 0, length));
        int bone = h.boneIndex;
        var target = LocalTransform.Relative(key.Matrix() * World(h.boneNewParentIndex),
            World(mdl.theBones[bone].parentBoneIndex));
        // Source reverses only the positional fade for partial hierarchy weights.
        var rest = locals[bone];
        locals[bone] = t >= 1 ? target : new(Vector3.Lerp(target.Position, rest.Position, t),
            Quaternion.Slerp(rest.Rotation, target.Rotation, t));
    }

    private static Vector3 Position(SourceVector48bits v) => new((float)v.x, (float)v.y, (float)v.z);

    private static Quaternion Packed(double x, double y, double z, double sign)
    {
        // Quantization near a half turn can put xyz just outside the unit sphere.
        // Round each component to float before reconstructing w, as for
        // the Studio packed formats. Near 180 degrees the order matters.
        float a = (float)x, b = (float)y, c = (float)z;
        float w = (float)sign * MathF.Sqrt(Math.Max(0, 1 - a * a - b * b - c * c));
        return Quaternion.Normalize(new(a, b, c, w));
    }

    private static Vector3 Values(SourceMdlAnimationValuePointer values, int frame) =>
        new(Axis(values.theAnimXValues, frame), Axis(values.theAnimYValues, frame), Axis(values.theAnimZValues, frame));

    private static short Axis(List<SourceMdlAnimationValue>? data, int frame)
    {
        if (data is not { Count: > 0 }) return 0;
        for (int i = 0; i < data.Count;)
        {
            var run = data[i++];
            if (run.valid == 0 || run.valid > run.total || run.valid > data.Count - i)
                throw SourceAdapter.Invalid("Invalid animation run.");
            if (frame < run.total) return data[i + Math.Min(frame, run.valid - 1)].value;
            frame -= run.total;
            i += run.valid;
        }
        throw SourceAdapter.Invalid("Animation does not cover the requested frame.");
    }
}

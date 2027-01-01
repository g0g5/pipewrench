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

    internal static Vector3 Vector(SourceVector v) => new((float)v.x, (float)v.y, (float)v.z);

    internal static Quaternion RotationOf(SourceQuaternion q)
    {
        Quaternion value = new((float)q.x, (float)q.y, (float)q.z, (float)q.w);
        float length = value.LengthSquared();
        if (!float.IsFinite(length)) throw SourceAdapter.Invalid("Invalid bone rotation.");
        return length == 0 ? Quaternion.Identity : Quaternion.Normalize(value);
    }
}

// Decode each endpoint separately: the next key can reside in a different
// MDL/ANI section, including the dedicated terminal section.
internal static class SourceAnimation
{
    internal static LocalTransform[] Sample(SourceMdlFileData49 mdl, SourceMdlAnimationDesc49 anim, double cycle)
    {
        double frame = cycle * (anim.frameCount - 1);
        int start = (int)frame;
        var result = Key(mdl, anim, start);
        if (frame == start) return result;
        var end = Key(mdl, anim, start + 1);
        for (int i = 0; i < result.Length; i++)
            result[i] = LocalTransform.Mix(result[i], end[i], (float)(frame - start));
        return result;
    }

    private static LocalTransform[] Key(SourceMdlFileData49 mdl, SourceMdlAnimationDesc49 anim, int frame)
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
            frame = terminal ? 0 : frame % anim.sectionFrameCount;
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
            q = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, angles.Z) *
                Quaternion.CreateFromAxisAngle(Vector3.UnitY, angles.Y) *
                Quaternion.CreateFromAxisAngle(Vector3.UnitX, angles.X);
        }
        return new(p, q);
    }

    private static Vector3 Position(SourceVector48bits v) => new((float)v.x, (float)v.y, (float)v.z);

    private static Quaternion Packed(double x, double y, double z, double sign)
    {
        // Quantization near a half turn can put xyz just outside the unit sphere.
        double w = sign * Math.Sqrt(Math.Max(0, 1 - x * x - y * y - z * z));
        return Quaternion.Normalize(new((float)x, (float)y, (float)z, (float)w));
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

using System.Numerics;
using Pipewrench.Assets.Studio;
using static Pipewrench.Assets.Studio.SourceMdlAnimationDesc49;

namespace Pwmv.Core.Source;

internal static class SourceMix
{
    internal static Matrix4x4[] World(SourceMdlFileData49 mdl, LocalTransform[] locals)
    {
        var world = new Matrix4x4[locals.Length];
        for (int i = 0; i < locals.Length; i++)
        {
            int parent = mdl.theBones[i].parentBoneIndex;
            world[i] = locals[i].Matrix();
            if (parent >= 0) world[i] *= world[parent];
        }
        return world;
    }

    internal static LocalTransform[] Sample(SourceMdlFileData49 root, SourceClip clip, SourceBlend[] tracks,
        double cycle)
    {
        var result = root.theBones.Select(LocalTransform.Bind).ToArray();
        double total = 0;
        foreach (var (animation, weight) in tracks)
        {
            var keys = SourceAnimation.Sample(clip.Group.Mdl, animation, cycle);
            total += weight;
            float t = (float)(weight / total);
            for (int i = 0; i < keys.Length; i++)
            {
                int master = clip.Group.Bones[i];
                if (master < 0 || clip.Sequence.theBoneWeights?[i] <= 0) continue;
                ref var joint = ref result[master];
                if (t >= 1)
                {
                    joint = keys[i];
                    continue;
                }
                var rotation = Fixed(root, master)
                    ? Quaternion.Normalize(joint.Rotation * (1 - t) + keys[i].Rotation * t)
                    : Quaternion.Lerp(joint.Rotation, keys[i].Rotation, t);
                if (!float.IsFinite(rotation.LengthSquared()))
                    throw SourceAdapter.Invalid("Degenerate rotation in animation blend.");
                joint = new(Vector3.Lerp(joint.Position, keys[i].Position, t), rotation);
            }
        }
        return result;
    }

    internal static void Accumulate(SourceMdlFileData49 root, SourceClip clip, LocalTransform[] dest,
        LocalTransform[] src, float weight)
    {
        int flags = clip.Sequence.flags;
        Span<float> weights = dest.Length <= 256 ? stackalloc float[dest.Length] : new float[dest.Length];
        weights.Clear();
        for (int i = 0; i < clip.Group.Bones.Length; i++)
        {
            int bone = clip.Group.Bones[i];
            if (bone >= 0) weights[bone] = weight * (float)(clip.Sequence.theBoneWeights?[i] ?? 1);
        }
        if ((flags & STUDIO_WORLD) != 0)
        {
            WorldBlend(root, dest, src, weights);
            return;
        }
        for (int i = 0; i < dest.Length; i++)
        {
            float t = weights[i];
            if (t <= 0) continue;
            ref var rest = ref dest[i];
            var key = src[i];
            if ((flags & STUDIO_DELTA) != 0)
            {
                var delta = Quaternion.Slerp(Quaternion.Identity, key.Rotation, t);
                var q = (flags & STUDIO_POST) != 0 ? rest.Rotation * delta : delta * rest.Rotation;
                rest = new(rest.Position + key.Position * t, Quaternion.Normalize(q));
            }
            else if (t >= 1) rest = key;
            else if (Fixed(root, i) && Quaternion.Dot(rest.Rotation, key.Rotation) < 0)
            {
                // A fixed-alignment bone has already selected the quaternion
                // hemisphere. Preserve it even for arcs longer than 180 degrees.
                float angle = MathF.Acos(Math.Max(-1, Quaternion.Dot(rest.Rotation, key.Rotation)));
                var q = rest.Rotation * MathF.Sin(angle * (1 - t)) + key.Rotation * MathF.Sin(angle * t);
                rest = new(Vector3.Lerp(rest.Position, key.Position, t),
                    q.LengthSquared() < 1e-12f ? rest.Rotation : Quaternion.Normalize(q));
            }
            else rest = LocalTransform.Mix(rest, key, t);
        }
    }

    private static bool Fixed(SourceMdlFileData49 root, int i) =>
        (root.theBones[i].flags & SourceMdlBone.BONE_FIXED_ALIGNMENT) != 0;

    private static void WorldBlend(SourceMdlFileData49 root, LocalTransform[] dest, LocalTransform[] src,
        ReadOnlySpan<float> weights)
    {
        var before = World(root, dest);
        var target = World(root, src);
        var rotations = new Quaternion[dest.Length];
        for (int i = 0; i < dest.Length; i++)
        {
            int parent = root.theBones[i].parentBoneIndex;
            var basis = parent < 0 ? Quaternion.Identity : rotations[parent];
            if (weights[i] <= 0)
            {
                rotations[i] = basis * dest[i].Rotation;
                continue;
            }
            rotations[i] = Quaternion.Normalize(Quaternion.Slerp(
                Quaternion.CreateFromRotationMatrix(before[i]), Quaternion.CreateFromRotationMatrix(target[i]), weights[i]));
            var offset = parent < 0 ? dest[i].Position : Vector3.Lerp(dest[i].Position, src[i].Position, weights[i]);
            dest[i] = new(offset, Quaternion.Conjugate(basis) * rotations[i]);
        }
    }
}

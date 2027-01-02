using System.Numerics;
using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;
using static Pipewrench.Assets.Studio.SourceMdlBone;
using static Pwmv.Core.Source.LocalTransform;

namespace Pwmv.Core.Source;

internal static class SourceProcedures
{
    internal static void Apply(SourceLibrary library, LocalTransform[] locals, Matrix4x4[] world, List<Warning> warnings)
    {
        const int alwaysProcedural = 4;
        var bones = library.Root.theBones;
        var changed = new bool[world.Length];
        for (int i = 0; i < world.Length; i++)
        {
            var bone = bones[i];
            int parent = bone.parentBoneIndex;
            var basis = parent < 0 ? Matrix4x4.Identity : world[parent];
            if (parent >= 0 && changed[parent])
            {
                world[i] = locals[i].Matrix() * basis;
                changed[i] = true;
            }
            if ((bone.flags & alwaysProcedural) == 0) continue;
            switch (bone.proceduralRuleType)
            {
                case STUDIO_PROC_AXISINTERP when bone.theAxisInterpBone is { } axis:
                    world[i] = Axis(axis, Control(axis.control)).Matrix() * basis;
                    break;
                case STUDIO_PROC_QUATINTERP when bone.theQuatInterpBone is { } quat:
                    world[i] = Triggers(quat, Control(quat.controlBoneIndex)) * basis;
                    break;
                case STUDIO_PROC_AIMATBONE or STUDIO_PROC_AIMATATTACH when bone.theAimAtBone is { } aim:
                    int target = aim.aimBoneOrAttachmentIndex;
                    Vector3 point;
                    if (bone.proceduralRuleType == STUDIO_PROC_AIMATATTACH)
                    {
                        if ((uint)target >= library.Attachments.Count)
                            throw SourceAdapter.Invalid("Invalid procedural attachment.");
                        var (data, index) = library.Attachments[target];
                        point = (SourcePoseSampler.AttachmentLocal(data) * world[index]).Translation;
                    }
                    else point = BoneMatrix(target).Translation;
                    world[i] = Aim(aim, RotationOf(bone.quat), BoneMatrix(aim.parentBoneIndex), point);
                    break;
                case 0:
                    continue;
                default:
                    string effect = bone.proceduralRuleType == STUDIO_PROC_JIGGLE ? "jiggleBones" : "proceduralBones";
                    warnings.Add(new("pose_incomplete", $"Unavailable {effect} on {bone.theName}."));
                    continue;
            }
            changed[i] = true;
        }

        Matrix4x4 BoneMatrix(int index) => (uint)index < world.Length
            ? world[index] : throw SourceAdapter.Invalid("Invalid procedural bone.");

        Quaternion Control(int index)
        {
            var matrix = BoneMatrix(index);
            int parent = bones[index].parentBoneIndex;
            return Relative(matrix, parent < 0 ? Matrix4x4.Identity : world[parent]).Rotation;
        }
    }

    private static LocalTransform Axis(SourceMdlAxisInterpBone rule, Quaternion control)
    {
        if ((uint)rule.axis >= 3) throw SourceAdapter.Invalid("Invalid interpolation axis.");
        var axis = rule.axis switch { 0 => Vector3.UnitX, 1 => Vector3.UnitY, _ => Vector3.UnitZ };
        Vector3 direction = Vector3.Transform(axis, control);
        float sum = 0;
        var result = Identity;
        for (int i = 0; i < 3; i++)
        {
            float weight = MathF.Abs(direction[i]);
            if (weight == 0) continue;
            int index = i * 2 + (direction[i] < 0 ? 1 : 0);
            var key = new LocalTransform(Vector(rule.pos[index]), RotationOf(rule.quat[index]));
            sum += weight;
            result = Mix(result, key, weight / sum);
        }
        return result;
    }

    private static Matrix4x4 Triggers(SourceMdlQuatInterpBone rule, Quaternion control)
    {
        if (rule.theTriggers is not { Count: > 0 } triggers)
            throw SourceAdapter.Invalid("Missing quaternion triggers.");
        float sum = 0;
        Vector3 position = default;
        Quaternion rotation = default;
        foreach (var t in triggers)
        {
            float dot = MathF.Abs(Quaternion.Dot(RotationOf(t.trigger), control));
            float angle = 2 * MathF.Acos(Math.Min(dot, 1));
            float weight = 1 - angle * (float)t.inverseToleranceAngle;
            if (weight <= 0) continue;
            sum += weight;
            position += weight * Vector(t.pos);
            var q = RotationOf(t.quat);
            rotation += q * (Quaternion.Dot(rotation, q) < 0 ? -weight : weight);
        }
        if (sum <= .001f) return new LocalTransform(Vector(triggers[0].pos), RotationOf(triggers[0].quat)).Matrix();
        // SDK release builds feed the weighted mean directly into the
        // matrix. Normalizing it drops the scale seen in multi-trigger wrists.
        var matrix = Matrix4x4.CreateFromQuaternion(rotation * (1 / sum));
        matrix.Translation = position / sum;
        return matrix;
    }

    private static Matrix4x4 Aim(SourceMdlAimAtBone rule, Quaternion bind, Matrix4x4 parent, Vector3 target)
    {
        var origin = Vector3.Transform(Vector(rule.basePos), parent);
        var aim = Vector(rule.aim);
        var rest = Matrix4x4.CreateFromQuaternion(bind) * parent;
        rest.Translation = origin;
        if (aim.LengthSquared() < 1e-12f || Vector3.DistanceSquared(target, origin) < 1e-12f) return rest;
        var forward = Vector3.Normalize(target - origin);
        aim = Vector3.Normalize(aim);
        var axis = Vector3.Cross(aim, forward);
        float cos = Vector3.Dot(aim, forward);
        var rotation = cos > -.999999f ? Quaternion.Normalize(new(axis, 1 + cos)) :
            Quaternion.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(aim,
                MathF.Abs(aim.Z) < .9f ? Vector3.UnitZ : Vector3.UnitY)), MathF.PI);

        // Align roll by projecting both up vectors into the plane normal
        // to the sight line. A collinear up vector leaves roll unconstrained.
        var up = Vector(rule.up);
        var a = Vector3.Cross(forward, Vector3.Transform(up, rotation));
        var b = Vector3.Cross(forward, Vector3.TransformNormal(up, rest));
        if (a.LengthSquared() > 1e-12f && b.LengthSquared() > 1e-12f)
        {
            float roll = MathF.Atan2(Vector3.Dot(forward, Vector3.Cross(a, b)), Vector3.Dot(a, b));
            rotation = Quaternion.CreateFromAxisAngle(forward, roll) * rotation;
        }
        return new LocalTransform(origin, rotation).Matrix();
    }
}

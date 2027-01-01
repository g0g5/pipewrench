using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Source;

internal readonly record struct SourceBlend(SourceMdlAnimationDesc49 Animation, double Weight)
{
    internal static SourceBlend[] Defaults(SourceClip clip)
    {
        var desc = clip.Sequence;
        if (desc.theAnimDescIndexes is not { Count: > 0 } indices) return [];
        double x = Coordinate(clip, 0), y = Coordinate(clip, 1);
        int column = (int)x, row = (int)y;
        x -= column;
        y -= row;
        List<SourceBlend> active = [];
        Add(0, 0, (1 - x) * (1 - y));
        Add(1, 0, x * (1 - y));
        Add(0, 1, (1 - x) * y);
        Add(1, 1, x * y);
        return active.ToArray();

        void Add(int dx, int dy, double weight)
        {
            if (weight <= 0) return;
            int slot = column + dx + desc.groupSize[0] * (row + dy);
            int index = indices[slot];
            var anim = clip.Group.Mdl.theAnimationDescs[index];
            if (anim.frameCount <= 0 || !float.IsFinite(anim.fps) || anim.fps < 0)
                throw SourceAdapter.Invalid("Invalid sequence timing.");
            active.Add(new(anim, weight));
        }
    }

    internal static double DefaultValue(SourceMdlPoseParamDesc p) =>
        p.startingValue < 0 && p.endingValue > 0 ? 0 : (p.startingValue + (double)p.endingValue) * .5;

    private static double Coordinate(SourceClip clip, int axis)
    {
        var d = clip.Sequence;
        int count = d.groupSize[axis], id = d.paramIndex[axis];
        if (count < 2 || id < 0) return 0;
        var mdl = clip.Group.Mdl;
        if (id >= (mdl.thePoseParamDescs?.Count ?? 0))
            throw SourceAdapter.Invalid("Invalid sequence pose parameter.");
        double value = DefaultValue(mdl.thePoseParamDescs![id]);
        if (d.thePoseKeys is { Count: > 0 } keys)
        {
            int start = axis == 0 ? 0 : d.groupSize[0];
            bool ascending = keys[start] <= keys[start + count - 1];
            for (int i = 0; i < count - 1; i++)
            {
                double a = keys[start + i], b = keys[start + i + 1];
                if (ascending ? value <= b : value >= b)
                    return i + Fraction(value, a, b);
            }
            return count - 1;
        }
        return Fraction(value, d.paramStart[axis], d.paramEnd[axis]) * (count - 1);
    }

    private static double Fraction(double value, double a, double b)
    {
        if (!double.IsFinite(value + a + b)) throw SourceAdapter.Invalid("Invalid sequence blend range.");
        return a == b ? 0 : Math.Clamp((value - a) / (b - a), 0, 1);
    }

    internal static Sequence Describe(Choice item, SourceMdlSequenceDesc desc, SourceBlend[] choices)
    {
        double frames = 0, fps = 0, cycles = 0;
        foreach (var (anim, weight) in choices)
        {
            frames += anim.frameCount * weight;
            fps += anim.fps * weight;
            if (anim.frameCount > 1) cycles += anim.fps * weight / (anim.frameCount - 1);
        }
        int count = Math.Max(1, (int)(frames + .01));
        return new(item, count, count - 1, fps, cycles > 0 ? 1 / cycles : 0,
            (desc.flags & SourceMdlAnimationDesc49.STUDIO_LOOPING) != 0);
    }
}

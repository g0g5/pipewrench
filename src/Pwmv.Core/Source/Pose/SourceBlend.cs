using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Source;

internal sealed class SourceParameters
{
    private readonly double[] units, normalized;

    internal SourceParameters(SourceLibrary library, IReadOnlyDictionary<string, float>? inputs)
    {
        units = new double[library.Parameters.Count];
        normalized = new double[units.Length];
        for (int i = 0; i < units.Length; i++)
        {
            var p = library.Parameters[i];
            double v = SourceBlend.DefaultValue(p);
            if (inputs != null && inputs.TryGetValue(p.theName, out float value))
            {
                v = value;
                if (p.loopingRange > 0)
                {
                    double center = (p.startingValue + (double)p.endingValue) / 2;
                    v -= p.loopingRange * Math.Floor((v - center) / p.loopingRange + .5);
                }
            }
            double span = (double)p.endingValue - p.startingValue;
            normalized[i] = span == 0 ? 0 : Math.Clamp((v - p.startingValue) / span, 0, 1);
            units[i] = p.startingValue + normalized[i] * span;
        }
    }

    internal double Value(int i) => i < 0 ? 0 : units[i];
    internal double Cycle(int i) => i < 0 ? 0 : normalized[i];
}

internal readonly record struct SourceBlend(SourceMdlAnimationDesc49 Animation, double Weight)
{
    // Timing and IK use the four bilinear weights. Bone transforms use
    // barycentric coordinates on a grid of alternating diagonals.
    internal static SourceBlend[] Select(SourceClip clip, SourceParameters parameters, bool triangulate)
    {
        var desc = clip.Sequence;
        if (desc.theAnimDescIndexes is not { Count: > 0 } indices) return [];
        double x = Coordinate(clip, parameters, 0), y = Coordinate(clip, parameters, 1);
        int column = (int)x, row = (int)y;
        x -= column;
        y -= row;
        List<SourceBlend> active = [];
        if (triangulate)
        {
            x = Snap(x);
            y = Snap(y);
        }
        if (triangulate && x is > 0 and < 1 && y is > 0 and < 1)
        {
            // Rotate odd cells a quarter turn so the diagonal and the
            // order of the three quaternion blends are both preserved.
            bool odd = ((column + row) & 1) != 0;
            if (odd) (x, y) = (1 - y, x);
            int first = x > y ? 0 : 1;
            double a = first == 0 ? 1 - x : x;
            double b = Math.Abs(x - y);
            if (b < .001) b = 0;
            Corner(first, first, a);
            Corner(1 - first, first, b);
            Corner(1 - first, 1 - first, 1 - a - b);

            void Corner(int u, int v, double weight) =>
                Add(odd ? v : u, odd ? 1 - u : v, weight);
        }
        else
        {
            Add(0, 0, (1 - x) * (1 - y));
            Add(1, 0, x * (1 - y));
            Add(0, 1, (1 - x) * y);
            Add(1, 1, x * y);
        }
        static double Snap(double t) => t < .001 ? 0 : t > .999 ? 1 : t;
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

    private static double Coordinate(SourceClip clip, SourceParameters parameters, int axis)
    {
        var d = clip.Sequence;
        int count = d.groupSize[axis], id = d.paramIndex[axis];
        if (count < 2 || id < 0) return 0;
        int master = clip.Group.PoseIndex(id);
        if (master < 0) return 0;
        double value = parameters.Value(master);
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

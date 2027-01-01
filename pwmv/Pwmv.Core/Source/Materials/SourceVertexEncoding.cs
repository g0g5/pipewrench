using System.Numerics;

namespace Pwmv.Core.Source.Materials;

// DX9's UBYTE4 stream stores an octant and two six-bit barycentric
// coordinates per direction. The two axes fold independently before
// truncation to bytes, so a folded coordinate rounds up instead of down.
// Evaluating the resulting lattice point directly avoids an intermediate
// packed vertex stream. Apply to VVD directions, before bone rotation.
internal static class SourceVertexEncoding
{
    internal static Vector3 Direction(Vector3 value, float handedness = 1)
    {
        var a = Vector3.Abs(value);
        float sum = a.X + a.Y + a.Z;
        if (!(sum > 0) || !float.IsFinite(sum)) return value;

        static float Quantize(float coordinate, bool reverse)
        {
            // Rounding at the byte's original magnitude matters for values
            // lying within a few float ULPs of an integer grid line.
            float grid = reverse ? 63 - coordinate : 192 + coordinate;
            return reverse ? 63 - MathF.Floor(grid) : MathF.Floor(grid) - 192;
        }

        float x = Quantize(63 * (a.X / sum), (value.X < 0) != (value.Z < 0));
        float y = Quantize(63 * (a.Y / sum), (value.Y < 0) != (handedness < 0));
        return new(value.X < 0 ? -x : x, value.Y < 0 ? -y : y,
            (value.Z < 0 ? -1 : 1) * (63 - x - y));
    }
}

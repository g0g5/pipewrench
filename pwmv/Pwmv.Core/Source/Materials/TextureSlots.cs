using System.Numerics;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Source.Materials;

// t0..8 are program-specific 2D maps. t9..14 hold a material's named
// environment. The scene's optional override of env_cubemap stays at t15.
internal sealed class TextureSlots
{
    private static readonly Texture Empty = new(1, 1, new byte[4], false);
    private readonly List<Texture> slots = [];
    private int borders, points;

    internal IReadOnlyList<Texture> Images => slots;
    internal Vector4 Sampling => new(borders, points, 0, 0);

    // 0 off, 1 procedural preview, 2 named cube, 3 mounted preview.
    internal static int Environment(bool preview, VtfTexture? cube) =>
        (preview ? 1 : 0) | (cube != null ? 2 : 0);

    internal void Set(int slot, VtfTexture? image)
    {
        if (image == null) return;
        while (slots.Count < slot) slots.Add(Empty);
        slots.AddRange(image.Faces);
        if ((image.Flags & 0x20000000) != 0) borders |= 1 << slot;
        if (image.Top.Filter == TextureFilter.Point) points |= 1 << slot;
    }
}

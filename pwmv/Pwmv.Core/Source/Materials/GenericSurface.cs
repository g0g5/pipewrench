using System.Numerics;
using System.Runtime.InteropServices;
using Pwmv.Core.Contracts;
using static Pwmv.Core.Source.Materials.MaterialParameters;

namespace Pwmv.Core.Source.Materials;

internal sealed class GenericSurface(VtfTexture? albedo, bool unlit)
{
    internal VtfTexture? Detail, Mask, Cube;
    internal int DetailMode;
    internal bool UsePreview;

    // Fixed pairs of SRVs for level zero and the remaining levels. Empty
    // interior slots need a placeholder, trailing unused slots need none.
    private static readonly Texture Empty = new(1, 1, new byte[4], false);
    // Fixed LDR studio cube, in +X, -X, +Y, -Y, +Z, -Z order. A supplied
    // scene environment overrides this preview for env_cubemap.
    private static readonly VtfTexture Preview = new(
        new(3, 2, new byte[]
        {
            140, 144, 153, 255, 108, 112, 121, 255, 126, 128, 132, 255,
            121, 123, 128, 255, 181, 190, 204, 255,  75,  69,  63, 255
        }, true), null, 0x4000, 1, 1);

    private VtfTexture? Environment => UsePreview ? Preview : Cube;

    private IReadOnlyList<Texture> Textures()
    {
        List<Texture> slots = [];
        void Bind(int index, VtfTexture? image)
        {
            if (image == null) return;
            while (slots.Count < index) slots.Add(Empty);
            slots.Add(image.Top);
            if (image.Tail != null) slots.Add(image.Tail);
        }
        Bind(0, albedo);
        Bind(2, Detail);
        Bind(4, Mask);
        Bind(6, Environment);
        return slots;
    }

    private static float Bit(bool value) => value ? 1 : 0;

    internal Material Build(int index, string name, string shader, MaterialParameters p)
    {
        var transform = p.Transform("$basetexturetransform", Matrix3x2.Identity);
        var detailTransform = unlit
            ? p.Transform("$detailtexturetransform", transform) * Matrix3x2.CreateScale(p.Number("$detailscale", 4))
            : transform;
        var maskTransform = unlit ? p.Transform("$envmapmasktransform", transform) : transform;
        Vector3 color = Linear(p.Vector("$color", Vector3.One) * p.Vector("$color2", Vector3.One));
        float alpha = Math.Clamp(p.Number("$alpha", 1), 0, 1);
        bool vertexAlpha = p.Flag("$vertexalpha");
        bool vertexColor = p.Flag("$vertexcolor");
        bool hasEnv = UsePreview || Cube != null;
        bool baseMask = unlit && p.Flag("$basealphaenvmapmask") && hasEnv && Mask == null && albedo is { HasAlpha: true };
        bool tintByAlpha = !unlit && p.Flag("$blendtintbybasealpha");
        bool cut = p.Flag("$alphatest") && !baseMask && !tintByAlpha;
        float cutoff = p.Number("$alphatestreference");
        cutoff = cut ? cutoff > 0 ? cutoff : .5f : 0;
        bool additive = p.Flag("$additive");
        bool translucent = p.Flag("$translucent");
        bool blend = alpha < 1 || vertexAlpha ||
            (translucent && !cut && !baseMask && !tintByAlpha && albedo is { HasAlpha: true }) ||
            (DetailMode is 3 or 8 or 9 && Detail is { HasAlpha: true } && translucent);
        BlendMode mode = additive ? BlendMode.Additive : blend ? BlendMode.Alpha :
            cut ? BlendMode.Masked : BlendMode.Opaque;
        bool textureAlpha = !baseMask && !tintByAlpha && (cut || blend);
        bool noCull = p.Flag("$nocull");

        // MP HLMV's UnlitGeneric mode 0 control is unchanged when no factor
        // is supplied. Explicit strengths and the other modes remain independent.
        float detailAmount = unlit ? p.Number("$detailblendfactor", DetailMode == 0 ? 0 : 1) : 1;

        // Match b2 in SourceGeneric.hlsli. Keep UV transforms in two rows of
        // coefficients for dot(float3(uv, 1), row.xyz).
        Vector4[] data =
        [
            albedo?.Sampling ?? default, Detail?.Sampling ?? default, Mask?.Sampling ?? default, Environment?.Sampling ?? default,
            U(transform), V(transform), U(detailTransform), V(detailTransform), U(maskTransform), V(maskTransform),
            new(Bit(!unlit && p.Flag("$halflambert")), Bit(!unlit && p.Flag("$ambientonly")),
                // The lit blend state can use the flag without reading vertex alpha.
                Bit(unlit && vertexColor), Bit(unlit && vertexAlpha)),
            new(Bit(textureAlpha), Bit(tintByAlpha), unlit ? 0 : p.Number("$blendtintcoloroverbase"),
                Bit(unlit && p.Flag("$linearwrite"))),
            new(Detail == null ? -1 : DetailMode, detailAmount,
                Bit(baseMask), Bit(UsePreview)),
            new(unlit ? Linear(p.Vector("$detailtint", Vector3.One)) : Vector3.One, 0),
            new(unlit ? Linear(p.Vector("$envmaptint", Vector3.One)) : Vector3.One,
                unlit ? p.Number("$envmapcontrast") : 0),
            new(unlit ? p.Vector("$envmapsaturation", Vector3.One) : Vector3.One, 0)
        ];
        // A missing base still requires normal parameter classification for inspection.
        if (albedo == null) return Neutral(index, name, shader);
        return new(index, name, shader, unlit ? "source_unlit" : "source_lit", mode, noCull,
            cutoff, new Vector4(color, alpha), Textures(), MemoryMarshal.AsBytes(data.AsSpan()).ToArray(), [], [], []);
    }

    internal static Material Neutral(int index, string name, string shader) =>
        new(index, name, shader, "lit", BlendMode.Opaque, false, 0,
            new Vector4(.3f, .3f, .3f, 1), [], default, [], [], []);

    private static Vector4 U(Matrix3x2 m) => new(m.M11, m.M21, m.M31, 0);
    private static Vector4 V(Matrix3x2 m) => new(m.M12, m.M22, m.M32, 0);
}

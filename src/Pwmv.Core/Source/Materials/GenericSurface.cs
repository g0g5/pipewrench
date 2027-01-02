using System.Numerics;
using System.Runtime.InteropServices;
using Pwmv.Core.Contracts;
using static Pwmv.Core.Source.Materials.MaterialParameters;

namespace Pwmv.Core.Source.Materials;

internal sealed class GenericSurface(bool unlit, bool mp)
{
    internal VtfTexture? Detail, Mask, Cube, Bump, GlowMask, Exponent, Warp, SpecWarp, Baked;
    internal int DetailMode, Tree;
    internal bool UsePreview, Phong, BasePhong;

    internal Material Build(int index, string name, string shader, MaterialParameters p, VtfTexture? albedo)
    {
        var transform = p.Transform("$basetexturetransform", Matrix3x2.Identity);
        var detailTransform = p.Transform("$detailtexturetransform", transform) *
            Matrix3x2.CreateScale(p.Number("$detailscale", 4));
        var maskTransform = p.Transform("$envmapmasktransform", transform);
        var bumpTransform = unlit ? transform : p.Transform("$bumptransform", transform);
        Vector3 color = Linear(p.Vector("$color", Vector3.One) * p.Vector("$color2", Vector3.One));
        float alpha = Math.Clamp(p.Number("$alpha", 1), 0, 1);
        bool vertexAlpha = p.Flag("$vertexalpha");
        bool vertexColor = p.Flag("$vertexcolor");

        // In both HLMV model passes without a flashlight, Unlit modes 0 and 1
        // leave the base image unchanged. Still resolve and inspect the map.
        float amount = p.Number("$detailblendfactor", 1);
        bool layer = Detail != null && Tree == 0 && !(unlit && DetailMode is 0 or 1);
        bool tintByAlpha = !unlit && p.Flag("$blendtintbybasealpha");
        bool useFresnel = !unlit && p.Flag("$selfillumfresnel");
        bool glow = !unlit && p.Flag("$selfillum") &&
            (albedo is { HasAlpha: true } || GlowMask != null || useFresnel);
        if (Phong && glow) tintByAlpha = false;
        else if (tintByAlpha) glow = false;
        // Skin combines detail and Fresnel. Only ordinary bump excludes detail.
        bool fresnel = useFresnel && glow && (Phong || (Bump != null && !layer));
        bool normalMask = !unlit && p.Flag("$normalmapalphaenvmapmask") && Bump != null && (!fresnel || Phong);
        bool baseMask = p.Flag("$basealphaenvmapmask") && !normalMask && !tintByAlpha && !Phong;
        bool separateMask = Mask != null && !normalMask && !Phong;
        bool environment = (UsePreview || Cube != null) &&
            (Bump == null || !(baseMask || separateMask));
        baseMask &= !separateMask && environment && albedo is { HasAlpha: true };
        bool maskGlow = !unlit && p.Flag("$selfillum_envmapmask_alpha") && separateMask && !glow && environment;

        // A single owner for base alpha. In particular alpha used for
        // illumination, tint or an inverse reflection mask can't punch holes.
        bool alphaAvailable = !(baseMask || tintByAlpha || glow || (Phong && BasePhong));
        bool cut = p.Flag("$alphatest") && alphaAvailable;
        float cutoff = p.Number("$alphatestreference");
        cutoff = cut ? cutoff > 0 ? cutoff : .5f : 0;
        bool additive = p.Flag("$additive");
        bool translucent = p.Flag("$translucent");
        bool blend = alpha < 1 || vertexAlpha ||
            (translucent && !cut && alphaAvailable && albedo is { HasAlpha: true }) ||
            (layer && DetailMode is 3 or 8 or 9 && Detail is { HasAlpha: true } && translucent);
        BlendMode mode = additive ? BlendMode.Additive : blend ? BlendMode.Alpha :
            cut ? BlendMode.Masked : BlendMode.Opaque;
        bool noCull = p.Flag("$nocull");

        var slots = new TextureSlots();
        slots.Set(0, albedo);
        slots.Set(1, Detail);
        slots.Set(2, Mask);
        slots.Set(3, Bump);
        slots.Set(4, GlowMask);
        slots.Set(5, Exponent);
        slots.Set(6, Warp);
        slots.Set(7, SpecWarp);
        slots.Set(8, Baked);
        slots.Set(9, Cube);
        var envTint = p.Vector("$envmaptint", Vector3.One);
        bool warp = Warp != null && (!fresnel || Phong);
        bool pixelLight = Bump != null || warp || Phong;
        if (Baked != null && pixelLight) p.Unsupported.Add("$lightmap");

        // Constant order mirrors b2 in SourceGeneric.hlsli.
        Vector4[] data =
        [
            slots.Sampling, U(transform), V(transform), U(detailTransform), V(detailTransform),
            U(maskTransform), V(maskTransform), U(bumpTransform), V(bumpTransform),
            new(Bit(!unlit && p.Flag("$halflambert")), Bit(!unlit && p.Flag("$ambientonly")),
                Bit(unlit && vertexColor), Bit(unlit && vertexAlpha)),
            new(Bit(alphaAvailable && (cut || blend)), Bit(tintByAlpha),
                unlit ? 0 : p.Number("$blendtintcoloroverbase"), Bit(unlit && p.Flag("$linearwrite"))),
            new(layer ? DetailMode : -1, amount, Bit(pixelLight), Bit(Baked != null && !pixelLight)),
            new(Linear(p.Vector("$detailtint", Vector3.One)), Bit(warp)),
            new(Phong ? envTint : Linear(envTint), p.Number("$envmapcontrast")),
            new(p.Vector("$envmapsaturation", Vector3.One), environment ? TextureSlots.Environment(UsePreview, Cube) : 0),
            new(Bit(baseMask), Bit(separateMask), Bit(normalMask), Bump == null ? 0 : Bump.NormalXY ? 2 : 1),
            new(unlit ? Vector3.One : p.Vector("$selfillumtint", Vector3.One),
                maskGlow ? 3 : !glow ? 0 : GlowMask != null && (Bump == null || Phong) ? 2 : 1),
            new(unlit ? default : p.Vector("$selfillumfresnelminmaxexp", new(0, 1, 1)), Bit(fresnel)),
            .. Specular(p, !layer && !glow && !tintByAlpha && (BasePhong || albedo is { HasAlpha: false })),
            .. Wind(p)
        ];
        if (albedo == null) return Neutral(index, name, shader);
        return new(index, name, shader, unlit ? "source_unlit" : "source_lit", mode, noCull,
            cutoff, new Vector4(color, alpha), slots.Images, MemoryMarshal.AsBytes(data.AsSpan()).ToArray(), [], [], []);
    }

    private Vector4[] Specular(MaterialParameters p, bool allowFastPath)
    {
        if (!Phong) return new Vector4[5];
        var tint = p.Vector("$phongtint", Vector3.One);
        bool albedo = p.Flag("$phongalbedotint") && Exponent != null;
        if (tint == Vector3.Zero) tint = albedo ? -Vector3.One : Vector3.One;
        bool rim = p.Flag("$rimlight");
        bool fast = allowFastPath && Bump == null && Exponent == null && SpecWarp == null && !rim;
        return
        [
            new(1, Bit(BasePhong || fast), Bit(SpecWarp != null), Bit(Exponent != null)),
            new(p.Vector("$phongfresnelranges", new(0, .5f, 1)), p.Number("$phongboost", 1)),
            new(tint, p.Number("$phongexponent")),
            new(mp ? p.Number("$phongexponentfactor") : 0, Bit(p.Flag("$invertphongmask")),
                p.Number("$envmapfresnel"), Bit(rim)),
            new(Math.Max(1, p.Number("$rimlightexponent", 4)), p.Number("$rimlightboost", 1),
                Bit(p.Flag("$rimmask") && Exponent != null), Bit(fast))
        ];
    }

    private Vector4[] Wind(MaterialParameters p)
    {
        if (Tree == 0) return new Vector4[3];
        // At fixed time zero with the model root at the origin the trunk
        // and branch oscillators have zero phase, independent of speed.
        p.Number("$treeswayspeed", 1);
        p.Number("$treeswayspeedhighwindmultiplier", 2);
        p.Number("$treeswayscrumblespeed", 5);
        p.Number("$treeswayspeedlerpstart", 3);
        p.Number("$treeswayspeedlerpend", 6);
        return
        [
            new(Tree, p.Flag("$treeswaystatic") ? .5f : 0, p.Number("$treeswaystrength", 10),
                p.Number("$treeswayfalloffexp", 1.5f)),
            new(p.Number("$treeswayheight", 1000), p.Number("$treeswaystartheight", .1f),
                p.Number("$treeswayradius", 300), p.Number("$treeswaystartradius", .2f)),
            new(p.Number("$treeswayscrumblefrequency", 12), p.Number("$treeswayscrumblestrength", 10),
                p.Number("$treeswayscrumblefalloffexp", 1), 0)
        ];
    }

    internal static Material Neutral(int index, string name, string shader) =>
        new(index, name, shader, "lit", BlendMode.Opaque, false, 0,
            new Vector4(.3f, .3f, .3f, 1), [], default, [], [], []);

    private static Vector4 U(Matrix3x2 m) => new(m.M11, m.M21, m.M31, 0);
    private static Vector4 V(Matrix3x2 m) => new(m.M12, m.M22, m.M32, 0);
}

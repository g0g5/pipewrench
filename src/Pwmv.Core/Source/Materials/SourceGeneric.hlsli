#include "Scene.hlsli"
#include "SourceSampling.hlsli"

Texture2D Detail : register(t1);
Texture2D Mask : register(t2);
Texture2D Bump : register(t3);
Texture2D GlowMask : register(t4);
Texture2D ExponentMap : register(t5);
Texture2D LightWarp : register(t6);
Texture2D PhongWarp : register(t7);
Texture2D Lightmap : register(t8);
SamplerState DetailFilter : register(s1);
SamplerState MaskFilter : register(s2);
SamplerState BumpFilter : register(s3);
SamplerState GlowFilter : register(s4);
SamplerState ExponentFilter : register(s5);
SamplerState LightWarpFilter : register(s6);
SamplerState PhongWarpFilter : register(s7);
SamplerState LightmapFilter : register(s8);

cbuffer Generic : register(b2)
{
    float4 Sampling;
    float4 BaseU, BaseV, DetailU, DetailV, MaskU, MaskV, BumpU, BumpV;
    float HalfLambert, AmbientOnly, VertexColor, VertexAlpha;
    float TextureAlpha, TintByAlpha, TintReplace, LinearWrite;
    float DetailMode, DetailAmount, PixelLight, UseLightmap;
    float3 DetailTint; float UseWarp;
    float3 EnvTint; float EnvContrast;
    float3 EnvSaturation; float EnvironmentMode;
    float InvertBaseAlpha, SeparateMask, NormalMask, BumpMode;
    float3 GlowTint; float GlowMode;
    float3 GlowRange; float GlowFresnel;
    float Phong, BasePhong, UseSpecWarp, HasExponentMap;
    float3 Ranges; float Boost;
    float3 SpecTint; float SpecPower;
    float PowerFactor, InvertPhong, EnvFresnel, Rim;
    float RimPower, RimBoost, RimMask, FastPhong;
    float TreeMode, Wind, Strength, Falloff;
    float Height, StartHeight, Radius, StartRadius;
    float Frequency, Flutter, FlutterFalloff, Pad;
};

// Preview time and model-to-world translation are both fixed at zero.
float3 Sway(float3 p)
{
    float z = p.z - StartHeight * Height;
    float h = saturate(z / max(.0001, Height * (1 - StartHeight)));
    float r = saturate(length(p.xy - Radius * StartRadius) / max(.0001, Radius * (1 - StartRadius)));
    float side = 1 - saturate(abs(p.x + p.y) / max(.0001, sqrt(2.) * length(p.xy)));
    float branch = TreeMode == 1 && z >= 0 ? .4 * side * r : 0;
    float3 offset = float3(Wind, Wind, 0) * Strength * (.1 * pow(h, Falloff) + branch);
    if (TreeMode == 2 ? z <= 0 : z >= 0)
    {
        float3 ripple = sin(Frequency * UnitOr(p.yzx, 0)) * (sqrt(2.) * Wind * Flutter * pow(r, FlutterFalloff));
        offset += TreeMode == 2 ? ripple * float3(.5,.5,1) : ripple;
    }
    return p + offset;
}

PixelInput VSMain(VertexInput v)
{
#if SOURCE_LIT
    if (TreeMode && Wind) v.Position = Sway(v.Position);
#endif
    PixelInput p = Project(v);
    p.Color.rgb = VertexColor ? v.Color.rgb : 1;
    p.Color.a = VertexAlpha ? v.Color.a : 1;
#if SOURCE_LIT
    float3 n = normalize(v.Normal);
    p.Color.rgb = Ambient(n) + (AmbientOnly ? 0 : Lambert(n, HalfLambert));
#endif
    return p;
}

float2 TransformUv(float2 uv, float4 u, float4 v)
{
    float3 q = float3(uv, 1);
    return float2(dot(q, u.xyz), dot(q, v.xyz));
}

// Modes 5 and 6 contribute after diffuse lighting and modulation.
float4 Layer(float4 base, float4 detail)
{
    float f = DetailAmount;
    float3 mix = detail.rgb;
    if (DetailMode == 7) mix = lerp(detail.rrr, detail.aaa, base.a);
    if (DetailMode == 0 || DetailMode == 7) base.rgb *= 1 + f * (2 * mix - 1);
    if (DetailMode == 1) base.rgb += mix * f;
    if (DetailMode == 2) base.rgb = lerp(base.rgb, mix, detail.a * f);
    if (DetailMode == 3) base = lerp(base, detail, f);
    if (DetailMode == 4) base = float4(lerp(base.rgb, mix, (1 - base.a) * f), detail.a);
    if (DetailMode == 8) base *= lerp(1, detail, f);
    if (DetailMode == 9) base.a *= lerp(1, detail.a, f);
    return base;
}

float3 Lighting(float3 n, float3 interpolated, float2 uv)
{
    float3 result = interpolated;
    if (UseLightmap)
        result = pow(max(0, 2 * SampleMap(Lightmap, LightmapFilter, uv, 8, Sampling).rgb), 2.2);
    else if (PixelLight)
    {
        float3 direct = Lambert(n, HalfLambert || Phong);
        if (UseWarp)
        {
            float x = dot(n, LightDirection);
            float u = HalfLambert || Phong ? .5 * (1 + x) : saturate(x);
            direct = 2 * LightColor * SampleMap(LightWarp, LightWarpFilter, float2(u,.5), 6, Sampling).rgb;
        }
        result = Ambient(n) + (AmbientOnly ? 0 : direct);
    }
    return result;
}

float3 Highlight(float2 uv, float3 n, float3 view, float3 albedo, float mask, float f, float grazing)
{
    float4 weights = HasExponentMap ? SampleMap(ExponentMap, ExponentFilter, uv, 5, Sampling) : 1;
    float exponent = PowerFactor ? 1 + PowerFactor * weights.r : SpecPower > 0 ? SpecPower : 1 + 149 * weights.r;
    if (FastPhong) exponent = max(0, PowerFactor ? PowerFactor : SpecPower);
    float3 tint = FastPhong ? 1 : SpecTint.x < 0 ? lerp(1, albedo, weights.g) : SpecTint;
    float3 direct = AmbientOnly ? 0 : LightColor * saturate(dot(n, LightDirection));
    float lobe = saturate(dot(reflect(-view, n), LightDirection));
    float intensity = exponent > 0 ? pow(lobe, exponent) : 1;
    float3 curve = UseSpecWarp ? SampleMap(PhongWarp, PhongWarpFilter, float2(intensity, f), 7, Sampling).rgb : f;
    float3 spec = direct * (intensity * Boost * mask) * curve;
    if (Rim)
    {
        float edge = grazing * grazing * (RimMask ? weights.a : 1);
        spec = max(spec, direct * pow(lobe, RimPower) * edge);
        spec += Ambient(view) * RimBoost * saturate(edge * n.z);
    }
    return tint * spec;
}

float3 Reflection(float3 ray, float alpha, float normalAlpha, float3 mask, float specMask, float f)
{
    float3 env = ReadCube(ray, EnvironmentMode) * EnvTint;
    if (Phong)
    {
        float a = NormalMask ? (GlowFresnel ? InvertPhong : specMask) : alpha;
        return env * (InvertPhong ? 1 - a : a) * lerp(1, f, EnvFresnel);
    }
    if (SeparateMask) env *= mask;
    if (InvertBaseAlpha) env *= 1 - alpha;
    if (NormalMask) env *= normalAlpha;
    env = lerp(env, env * env, EnvContrast);
    float gray = dot(env, float3(.299, .587, .114));
    return lerp(gray, env, EnvSaturation);
}

float4 PSMain(PixelInput p) : SV_Target
{
    float2 uv = TransformUv(p.Uv, BaseU, BaseV);
    float4 base = SampleMap(Albedo, AlbedoSampler, uv, 0, Sampling);
    float4 detail = 0;
    if (DetailMode >= 0)
    {
        detail = SampleMap(Detail, DetailFilter, TransformUv(p.Uv, DetailU, DetailV), 1, Sampling);
        detail.rgb *= DetailTint;
        base = Layer(base, detail);
    }
    float alpha = Tint.a * p.Color.a * (TextureAlpha ? base.a : 1);
    if (AlphaCutoff > 0) clip(alpha - AlphaCutoff);

    float3 albedo = base.rgb * Tint.rgb;
    if (TintByAlpha) albedo = lerp(base.rgb, lerp(albedo, Tint.rgb, TintReplace), base.a);
    float3 n = normalize(p.Normal);
    float3 view = normalize(Eye - p.Position);
    float4 mask = SeparateMask ? SampleMap(Mask, MaskFilter, TransformUv(p.Uv, MaskU, MaskV), 2, Sampling) : 1;
    float4 normal = float4(.5,.5,1,1);
    float specMask = 1, f = 1;
    float3 rgb = albedo * p.Color.rgb;
#if SOURCE_LIT
    if (BumpMode)
        normal = SampleMap(Bump, BumpFilter, TransformUv(p.Uv, BumpU, BumpV), 3, Sampling);
    if (!Phong || !BasePhong) n = MappedNormal(p, normal.xyz, BumpMode);
    rgb = albedo * Lighting(n, p.Color.rgb, uv);
    if (GlowMode)
    {
        float3 glow = GlowTint * albedo;
        float3 amount = base.a;
        if (GlowFresnel)
        {
            float face = pow(saturate(dot(normalize(p.Normal), view)), GlowRange.z);
            amount *= saturate(lerp(GlowRange.x / max(GlowRange.y, 1e-6), 1, face));
            glow *= GlowRange.y;
        }
        else if (GlowMode == 2) amount = SampleMap(GlowMask, GlowFilter, uv, 4, Sampling).rgb;
        else if (GlowMode == 3) amount = mask.a * 8;
        rgb = rgb * saturate(1 - amount) + glow * amount;
    }
    if (Phong)
    {
        float grazing = saturate(1 - dot(n, view));
        grazing *= grazing;
        f = lerp(Ranges.x, Ranges.y, saturate(grazing * 2)) +
            (Ranges.z - Ranges.y) * saturate(grazing * 2 - 1);
        specMask = BasePhong ? base.a : normal.a;
        rgb += Highlight(uv, n, view, base.rgb, specMask, f, grazing);
    }
#endif
    if (DetailMode == 5) rgb += detail.rgb * DetailAmount;
    if (DetailMode == 6)
    {
        float amount = DetailAmount;
        rgb += saturate(amount < .5 ? 4 * amount * (detail.rgb - .5) : 1 - (1 - detail.rgb) / max(.5, amount));
    }
    if (EnvironmentMode)
        rgb += Reflection(reflect(-view, n), base.a, normal.a, mask.rgb, specMask, f);
    if (LinearWrite)
        rgb = lerp(rgb / 12.92, pow(max(0,(rgb + .055) / 1.055), 2.4), step(.04045, rgb));
    return float4(rgb, alpha);
}

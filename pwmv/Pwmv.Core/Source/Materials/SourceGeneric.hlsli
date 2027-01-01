#include "Scene.hlsli"
#include "SourceSampling.hlsli"

Texture2D AlbedoTail : register(t1);
Texture2D Detail : register(t2);
Texture2D DetailTail : register(t3);
Texture2D Mask : register(t4);
Texture2D MaskTail : register(t5);
Texture2D CubeAtlas : register(t6);
Texture2D CubeTail : register(t7);

cbuffer Generic : register(b2)
{
    float4 BaseInfo, DetailInfo, MaskInfo, CubeInfo;
    float4 BaseU, BaseV, DetailU, DetailV, MaskU, MaskV;
    float HalfLambert, AmbientOnly, VertexColor, VertexAlpha;
    float TextureAlpha, TintByAlpha, TintReplace, LinearWrite;
    float DetailMode, DetailAmount, InvertBaseAlpha, PreviewCube;
    float4 DetailTint;
    float3 EnvTint; float EnvContrast;
    float4 EnvSaturation;
};

PixelInput VSMain(VertexInput v)
{
    PixelInput p = Project(v);
    p.Color.rgb = VertexColor ? v.Color.rgb : 1;
    p.Color.a = VertexAlpha ? v.Color.a : 1;
#if SOURCE_LIT
    float3 n = normalize(v.Normal);
    float diffuse = dot(n, LightDirection);
    float halfCosine = .5 * diffuse + .5;
    float factor = HalfLambert ? halfCosine * halfCosine : saturate(diffuse);
    p.Color.rgb *= Ambient(n) + (AmbientOnly ? 0 : factor) * LightColor;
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

float3 Reflection(PixelInput p, float alpha)
{
    float3 ray = reflect(normalize(p.Position - Eye), normalize(p.Normal));
    float3 env;
    if (PreviewCube && HasEnvironment) env = Environment.Sample(EnvironmentSampler, ray).rgb;
    else env = SampleVtfCube(CubeAtlas, CubeTail, ray, CubeInfo);
    if (MaskInfo.x > 0) env *= SampleVtf(Mask, MaskTail, TransformUv(p.Uv, MaskU, MaskV), MaskInfo).rgb;
    if (InvertBaseAlpha) env *= 1 - alpha;
    env *= EnvTint;
    env = lerp(env, env * env, EnvContrast);
    float gray = dot(env, float3(.299, .587, .114));
    return lerp(gray, env, EnvSaturation.xyz);
}

float4 PSMain(PixelInput p) : SV_Target
{
    float4 base = SampleVtf(Albedo, AlbedoTail, TransformUv(p.Uv, BaseU, BaseV), BaseInfo);
    float4 detail = 0;
#if !SOURCE_LIT
    if (DetailMode >= 0)
    {
        detail = SampleVtf(Detail, DetailTail, TransformUv(p.Uv, DetailU, DetailV), DetailInfo);
        detail.rgb *= DetailTint.rgb;
        base = Layer(base, detail);
    }
#endif
    float3 rgb = base.rgb * Tint.rgb;
    if (TintByAlpha) rgb = lerp(base.rgb, lerp(rgb, Tint.rgb, TintReplace), base.a);
    rgb *= p.Color.rgb;
    float alpha = Tint.a * p.Color.a * (TextureAlpha ? base.a : 1);
    if (AlphaCutoff > 0) clip(alpha - AlphaCutoff);
#if !SOURCE_LIT
    if (DetailMode == 5) rgb += detail.rgb * DetailAmount;
    if (DetailMode == 6)
    {
        float f = DetailAmount;
        rgb += saturate(f < .5 ? 4 * f * (detail.rgb - .5) : 1 - (1 - detail.rgb) / max(.5, f));
    }
    if (PreviewCube || CubeInfo.x > 0) rgb += Reflection(p, base.a);
    // Compensate for the shared sRGB render target on linear-write passes.
    if (LinearWrite)
        rgb = lerp(rgb / 12.92, pow(max(0,(rgb + .055) / 1.055), 2.4), step(.04045, rgb));
#endif
    return float4(rgb, alpha);
}

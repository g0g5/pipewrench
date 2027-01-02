#include "Scene.hlsli"
#include "SourceSampling.hlsli"

Texture2D Iris : register(t1);
Texture2D Glint : register(t2);
Texture2D Relief : register(t3);
Texture2D Occlusion : register(t4);
Texture2D Warp : register(t5);
SamplerState IrisFilter : register(s1);
SamplerState GlintFilter : register(s2);
SamplerState ReliefFilter : register(s3);
SamplerState OcclusionFilter : register(s4);
SamplerState WarpFilter : register(s5);

cbuffer Face : register(b2)
{
    float4 Sampling;
    float Kind, HalfLambert, ReliefMode, EnvironmentMode;
    float3 Center; float Radius;
    float3 Up; float HasIris;
    float4 IrisU, IrisV, GlintU, GlintV;
    float Dilation, Gloss, Parallax, BumpStrength;
    float3 OcclusionTint; float HasOcclusion;
    float Sphere, KillOutside, UseWarp, HasGlint;
    float3 Forward; float Illumination;
    float Power; float3 Reserved;
};

float AmbientLuminance()
{
    float3 sum = 0;
    [unroll] for (int i = 0; i < 6; i++) sum += AmbientCube[i].rgb;
    return dot(sum, float3(.299, .587, .114)) / 6;
}

PixelInput VSMain(VertexInput v)
{
    PixelInput p = Project(v);
    if (Kind == 2)
    {
        p.Color = float4(Diffuse(v.Normal), Illumination * saturate(dot(Forward, v.Normal)));
    }
    else
    {
        float3 n = UnitOr(v.Position - Center, v.Normal);
        float3 bend = Kind == 1 ? UnitOr(-IrisU.xyz, float3(0,1,0)) : Up;
        float3 lit = UnitOr(n - .5 * bend * dot(n, bend), n);
        p.Normal = n;
        p.Tangent.xyz = UnitOr(cross(Up, n), v.Tangent.xyz);
        p.Color.rgb = Ambient(lit) + (UseWarp ? 0 : Lambert(lit, HalfLambert));
        float cosAngle = dot(n, LightDirection);
        p.Color.a = HalfLambert ? .5 * (1 + cosAngle) : saturate(cosAngle);
    }
    return p;
}

float2 PlaneUv(float3 pos, float4 u, float4 v)
{
    return float2(dot(float4(pos,1), u), dot(float4(pos,1), v));
}

float3 Teeth(PixelInput p)
{
    float4 base = SampleMap(Albedo, AlbedoSampler, p.Uv, 0, Sampling);
    float3 color = base.rgb * p.Color.rgb;
    if (ReliefMode)
    {
        float4 map = SampleMap(Relief, ReliefFilter, p.Uv, 3, Sampling);
        float3 n = MappedNormal(p, map.xyz, ReliefMode);
        float3 reflected = reflect(normalize(p.Position - Eye), n);
        float exponent = Power > 0 ? Power : 1 + 149 * map.a;
        float highlight = pow(saturate(dot(reflected, LightDirection)), exponent);
        color = base.rgb * (Ambient(n) + Lambert(n, 1)) +
            LightColor * saturate(dot(n, LightDirection)) * highlight * base.a;
    }
    return color * p.Color.a;
}

float4 Eyes(PixelInput p)
{
    float4 base = SampleMap(Albedo, AlbedoSampler, p.Uv, 0, Sampling);
    float4 iris = HasIris ? SampleMap(Iris, IrisFilter, PlaneUv(p.Position, IrisU, IrisV), 1, Sampling) : 0;
    float3 color = lerp(base.rgb, iris.rgb, iris.a) * p.Color.rgb;
    if (HasGlint)
    {
        float light = saturate(AmbientLuminance());
        float gain = light > .01 ? 1 : light * smoothstep(0,.01,light);
        color += gain * SampleMap(Glint, GlintFilter, PlaneUv(p.Position, GlintU, GlintV), 2, Sampling).rgb;
    }
    return float4(color, base.a);
}

float3 EyeSurface(float3 pos, float3 ray, float3 n)
{
    float3 delta = Center - Eye;
    float along = dot(delta, ray);
    float3 closest = delta - along * ray;
    float h2 = Radius * Radius - dot(closest, closest);
    bool hit = h2 >= 0 && along > 0;
    if (Sphere && KillOutside && !hit) clip(-1);
    float3 projected = Eye + ray * (along - sqrt(max(0, h2)));
    return Sphere ? (hit ? projected : Center + Radius * n) : pos;
}

float3 EyeRefract(PixelInput p)
{
    float3 ray = normalize(p.Position - Eye);
    float3 n = normalize(p.Normal);
    float3 t = normalize(p.Tangent.xyz);
    float3 b = UnitOr(cross(n,t), Up);
    float3x3 basis = float3x3(t,b,n);
    float3 local = mul(basis, ray);
    float2 uv = PlaneUv(EyeSurface(p.Position, ray, n), IrisU, IrisV);
    float4 relief = ReliefMode ? SampleMap(Relief, ReliefFilter, uv, 3, Sampling) : float4(.5,.5,0,0);
    float2 shift = local.xy * float2(-1,1) * (Parallax * relief.b / max(.001, 1 - local.z));
    float2 planar = (uv - .5) * .5;
    float2 iris = planar - shift;
    float contraction = (saturate(Dilation) - .5) * 2.5 * saturate(1 - length(iris) * 5);
    float3 pigment = SampleMap(Albedo, AlbedoSampler, .5 + iris * (1 - contraction), 0, Sampling).rgb;
    float noise = .1 * SampleMap(Albedo, AlbedoSampler, .5 + planar + .5 * shift, 0, Sampling).a;
    float3 cornea = normalize(float3((relief.rg - .5) * BumpStrength + noise, 1));
    float3 reflected = reflect(ray, normalize(mul(cornea, basis)));
    float3 light = p.Color.rgb;
    if (UseWarp)
        light += 2 * LightColor * SampleMap(Warp, WarpFilter, float2(p.Color.a,.5), 5, Sampling).rgb;
    if (HasOcclusion)
        light *= lerp(OcclusionTint, 1, SampleMap(Occlusion, OcclusionFilter, p.Uv, 4, Sampling).rgb);

    // Recessed iris response and a separate glint from the convex cornea.
    float3 l = mul(basis, LightDirection);
    float3 irisNormal = cornea * float3(-2.5,-2.5,1);
    float3 refracted = normalize(float3(.5 * l.xy, max(.5, -l.z)));
    float profile = pow(abs(dot(refracted, irisNormal)), 6);
    float visibility = pow(saturate((1 + l.z) / .75), 4);
    float3 extra = .5 * relief.a * (LightColor * profile * visibility +
        AmbientLuminance() * saturate(-dot(irisNormal, local)));
    float glint = pow(saturate(dot(reflected, LightDirection)), 128);
    return (pigment + noise) * (light + extra) +
        light * Gloss * ReadCube(reflected, EnvironmentMode) + LightColor * glint;
}

float4 PSMain(PixelInput p) : SV_Target
{
    float4 result;
    if (Kind == 2) result = float4(Teeth(p), 1);
    else if (Kind == 1) result = float4(EyeRefract(p), 1);
    else result = Eyes(p);
    return result;
}

#ifndef PWMV_SOURCE_SAMPLING
#define PWMV_SOURCE_SAMPLING

// The renderer supplies SRGB views and independently filtered authored mips.
// VTF border mode needs transparent black outside the clamped texel centres.
float4 SampleMap(Texture2D tex, SamplerState state, float2 uv, uint slot, float4 sampling)
{
    float4 color = tex.Sample(state, uv);
    uint bit = 1u << slot;
    if ((uint)sampling.x & bit)
    {
        bool pointMode = ((uint)sampling.y & bit) != 0;
        uint w, h, levels;
        tex.GetDimensions(0, w, h, levels);
        float lod = clamp(tex.CalculateLevelOfDetail(state, uv), 0, levels - 1);
        float2 distance = min(uv, 1 - uv);
        float2 size = max(floor(float2(w, h) * exp2(-floor(lod))), 1);
        float2 a = saturate(.5 + distance * size);
        float2 b = saturate(.5 + distance * max(floor(size * .5), 1));
        float inside = all(uv >= 0) && all(uv < 1) ? 1 : 0;
        color *= pointMode ? inside : lerp(a.x * a.y, b.x * b.y, frac(lod));
    }
    return color;
}

float3 UnitOr(float3 v, float3 fallback)
{
    float d = dot(v, v);
    return d > 1e-12 ? v * rsqrt(d) : fallback;
}

float3 MappedNormal(PixelInput p, float3 encoded, float mode)
{
    float3 n = UnitOr(p.Normal, float3(1,0,0));
    if (!mode) return n;
    float3 m = encoded * 2 - 1;
    if (mode == 2) m.z = sqrt(saturate(1 - dot(m.xy, m.xy)));
    float3 t = UnitOr(p.Tangent.xyz, 0);
    float3 b = p.Tangent.w * cross(n, t);
    return UnitOr(m.x * t + m.y * b + m.z * n, n);
}

float3 Lambert(float3 n, float useHalf)
{
    float cosine = dot(n, LightDirection);
    float h = .5 * (1 + cosine);
    return LightColor * (useHalf ? h * h : saturate(cosine));
}

Texture2D EnvPX : register(t9);
Texture2D EnvNX : register(t10);
Texture2D EnvPY : register(t11);
Texture2D EnvNY : register(t12);
Texture2D EnvPZ : register(t13);
Texture2D EnvNZ : register(t14);
SamplerState FaceFilter : register(s9);

// Use the derivatives of the projected ray on the selected face, avoiding
// discontinuous derivatives of the face index at cube seams.
float3 ReadCube(float3 ray, float kind)
{
    if (!kind) return 0;
    if ((kind == 1 || kind == 3) && HasEnvironment)
        return Environment.Sample(EnvironmentSampler, ray).rgb;
    if (kind == 1)
    {
        // A fixed six-face LDR preview when the game has no viewer cube.
        float3 size = abs(ray);
        if (size.x >= max(size.y, size.z))
            return ray.x > 0 ? float3(.26,.28,.32) : float3(.15,.16,.19);
        if (size.y >= size.z)
            return ray.y > 0 ? float3(.21,.22,.23) : float3(.19,.20,.22);
        return ray.z > 0 ? float3(.46,.51,.60) : float3(.07,.06,.05);
    }

    float3 d = abs(ray);
    float3 axis, u, v;
    bool x = d.x >= max(d.y, d.z);
    bool y = !x && d.y >= d.z;
    if (x)
    {
        axis = float3(sign(ray.x),0,0);
        u = float3(0,0,-axis.x);
        v = float3(0,-1,0);
    }
    else if (y)
    {
        axis = float3(0,sign(ray.y),0);
        u = float3(1,0,0);
        v = float3(0,0,axis.y);
    }
    else
    {
        axis = float3(0,0,sign(ray.z));
        u = float3(axis.z,0,0);
        v = float3(0,-1,0);
    }

    float denom = max(dot(axis, ray), 1e-6);
    float2 face = float2(dot(ray, u), dot(ray, v)) / denom;
    float2 uv = .5 * (1 + face);
    float2x3 jacobian = float2x3(u - axis * face.x, v - axis * face.y) * (.5 / denom);
    float2 dx = mul(jacobian, ddx(ray)), dy = mul(jacobian, ddy(ray));
    if (x)
    {
        if (ray.x > 0) return EnvPX.SampleGrad(FaceFilter, uv, dx, dy).rgb;
        return EnvNX.SampleGrad(FaceFilter, uv, dx, dy).rgb;
    }
    if (y)
    {
        if (ray.y > 0) return EnvPY.SampleGrad(FaceFilter, uv, dx, dy).rgb;
        return EnvNY.SampleGrad(FaceFilter, uv, dx, dy).rgb;
    }
    if (ray.z > 0) return EnvPZ.SampleGrad(FaceFilter, uv, dx, dy).rgb;
    return EnvNZ.SampleGrad(FaceFilter, uv, dx, dy).rgb;
}
#endif

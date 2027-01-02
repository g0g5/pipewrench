#include "Scene.hlsli"

cbuffer Studio : register(b2)
{
    uint Flags;
    uint Width;
    uint Height;
    uint Padding;
};

float2 ChromeUv(float3 normal, float3 origin)
{
    float3 look = Eye - origin;
    float3 up = cross(look, CameraRight);
    up = dot(up, up) > 1e-10 ? normalize(up) : CameraUp;
    float3 right = cross(up, look);
    right = dot(right, right) > 1e-10 ? normalize(right) : CameraRight;
    return (1 + float2(dot(normal, right), -dot(normal, up))) * 32 / float2(Width, Height);
}

PixelInput VSMain(VertexInput v)
{
    PixelInput p = Project(v);
    float3 n = dot(v.Normal, v.Normal) > 0 ? normalize(v.Normal) : 0;
    if (Flags & 2) p.Uv = ChromeUv(n, v.Tangent.xyz);

    // Fitted to HL25's six-axis studio probes. 0x04 (FullBright) followed
    // ordinary lighting in the captures. FlatShade uses one light per model.
    float3 ambient = Ambient(n);
    float diffuse = saturate((dot(n, LightDirection) + 1) / 1.6);
    if (Flags & 1)
    {
        ambient = 0;
        [unroll] for (int i = 0; i < 6; ++i) ambient += AmbientCube[i].rgb / 6;
        diffuse = 0.78;
    }
    p.Color.rgb = pow(saturate(ambient + diffuse * LightColor), 0.8);
    return p;
}

float4 PSMain(PixelInput p) : SV_Target
{
    float4 texel = Albedo.Sample(AlbedoSampler, p.Uv);
    if (Flags & 0x40)
    {
        // A mask may coexist with additive blending. Keep the discarded
        // palette color out of filtered edges, then use full coverage.
        clip(texel.a - AlphaCutoff);
        texel.rgb /= max(texel.a, AlphaCutoff);
    }
    float3 rgb = pow(saturate(texel.rgb), 0.8) * p.Color.rgb;
    return float4(rgb, 1);
}

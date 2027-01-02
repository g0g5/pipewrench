#ifndef PWMV_SCENE
#define PWMV_SCENE

cbuffer Scene : register(b0)
{
    row_major float4x4 ViewProjection;
    float3 Eye; float Padding0;
    float3 CameraRight; float Padding1;
    float3 CameraUp; float Padding2;
    float3 LightDirection; float Padding3; // surface to light
    float3 LightColor; float Padding4;
    float4 AmbientCube[6]; // +X -X +Y -Y +Z -Z
};

cbuffer Surface : register(b1)
{
    float4 Tint;
    float AlphaCutoff;
    uint Blend; // 0 opaque, 1 masked, 2 alpha, 3 additive
    uint TextureCount;
    uint HasEnvironment;
};

// b2 belongs to the individual program. Slots t1..t14 pair with s1..s14.
Texture2D Albedo : register(t0);
SamplerState AlbedoSampler : register(s0);
TextureCube Environment : register(t15);
SamplerState EnvironmentSampler : register(s15);

struct VertexInput
{
    float3 Position : POSITION;
    float3 Normal : NORMAL;
    float4 Tangent : TANGENT;
    float2 Uv : TEXCOORD0;
    float4 Color : COLOR0;
};

struct PixelInput
{
    float4 ClipPosition : SV_Position;
    float3 Position : POSITION;
    float3 Normal : NORMAL;
    float4 Tangent : TANGENT;
    float2 Uv : TEXCOORD0;
    float4 Color : COLOR0;
};

PixelInput Project(VertexInput v)
{
    PixelInput p;
    p.ClipPosition = mul(float4(v.Position, 1), ViewProjection);
    p.Position = v.Position;
    p.Normal = v.Normal;
    p.Tangent = v.Tangent;
    p.Uv = v.Uv;
    p.Color = v.Color;
    return p;
}

float3 Ambient(float3 n)
{
    float3 weights = n * n;
    return weights.x * AmbientCube[n.x < 0 ? 1 : 0].rgb
         + weights.y * AmbientCube[n.y < 0 ? 3 : 2].rgb
         + weights.z * AmbientCube[n.z < 0 ? 5 : 4].rgb;
}

float3 Diffuse(float3 n)
{
    return Ambient(n) + LightColor * saturate(dot(n, LightDirection));
}

float4 BaseColor(PixelInput p)
{
    float4 texel = TextureCount ? Albedo.Sample(AlbedoSampler, p.Uv) : 1;
    return texel * Tint * p.Color;
}

float4 Finish(float4 color)
{
    if (Blend == 1) clip(color.a - AlphaCutoff);
    return color;
}
#endif

#include "Scene.hlsli"

PixelInput VSMain(VertexInput v) { return Project(v); }

float4 PSMain(PixelInput p) : SV_Target
{
    return float4(Diffuse(normalize(p.Normal)), 1);
}

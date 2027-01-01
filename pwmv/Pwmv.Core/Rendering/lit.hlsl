#include "Scene.hlsli"

PixelInput VSMain(VertexInput v) { return Project(v); }

float4 PSMain(PixelInput p) : SV_Target
{
    float4 color = BaseColor(p);
    color.rgb *= Diffuse(normalize(p.Normal));
    return Finish(color);
}

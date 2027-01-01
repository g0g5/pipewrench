#ifndef PWMV_SOURCE_SAMPLING
#define PWMV_SOURCE_SAMPLING

// The shared renderer accepts individual RGBA8 images. A VtfTexture uses
// one for mip zero and optionally one for the vertically stacked mip tail.
// info.xy = per-face dimensions, z = last mip, w = packed sampler flags.
// Load performs the view's sRGB conversion before interpolation.
float4 FetchTexel(Texture2D image, int2 cell, int2 origin, int2 size, uint flags)
{
    bool outside = (flags & 32) && (any(cell < 0) || any(cell >= size));
    int2 wrapped = cell;
    if (cell.x < 0) wrapped.x += size.x;
    if (cell.y < 0) wrapped.y += size.y;
    if (cell.x >= size.x) wrapped.x -= size.x;
    if (cell.y >= size.y) wrapped.y -= size.y;
    if (flags & 4) wrapped.x = clamp(cell.x, 0, size.x - 1);
    if (flags & 8) wrapped.y = clamp(cell.y, 0, size.y - 1);
    return outside ? 0 : image.Load(int3(origin + wrapped, 0));
}

float4 ReadLevel(Texture2D image, float2 uv, float4 info, int level, int face, int row)
{
    uint flags = (uint)info.w;
    int2 size = max(int2(info.xy) >> level, 1);
    int2 origin = int2(0, row);
    if (face >= 0)
    {
        origin.y *= 2;
        origin += int2(face < 3 ? face : face - 3, face < 3 ? 0 : 1) * size;
    }
    if (flags & 32) uv = clamp(uv, -1, 2);
    else
    {
        uv.x = flags & 4 ? saturate(uv.x) : frac(uv.x);
        uv.y = flags & 8 ? saturate(uv.y) : frac(uv.y);
    }
    float2 at = uv * size - ((flags & 1) ? 0 : .5);
    int2 cell = int2(floor(at));
    float2 t = flags & 1 ? 0 : frac(at);
    float4 a = FetchTexel(image, cell, origin, size, flags);
    float4 b = FetchTexel(image, cell + int2(1,0), origin, size, flags);
    float4 c = FetchTexel(image, cell + int2(0,1), origin, size, flags);
    float4 d = FetchTexel(image, cell + 1, origin, size, flags);
    return lerp(lerp(a, b, t.x), lerp(c, d, t.x), t.y);
}

float4 Filtered(Texture2D top, Texture2D tail, float2 uv, float4 info, float lod, int face)
{
    float l = clamp(lod, 0, info.z);
    if ((uint)info.w & 1) l = floor(l + .5);
    int level = (int)l;
    int row = 0;
    for (int j = 1; j < level; ++j) row += max((int)info.y >> j, 1);
    float4 src;
    if (level == 0) src = ReadLevel(top, uv, info, 0, face, 0);
    else src = ReadLevel(tail, uv, info, level, face, row);
    if (l > level)
    {
        if (level > 0) row += max((int)info.y >> level, 1);
        src = lerp(src, ReadLevel(tail, uv, info, level + 1, face, row), frac(l));
    }
    return src;
}

float4 SampleVtf(Texture2D top, Texture2D tail, float2 uv, float4 info)
{
    float2 dx = ddx(uv), dy = ddy(uv);
    float a = length(dx * info.xy), b = length(dy * info.xy);
    float major = max(a, b);
    // The fitted PC preview uses trilinear filtering by default. Anisotropic
    // maps additionally integrate along the longer screen-space derivative.
    float4 result = 0;
    if (((uint)info.w & 17) == 16 && major > 1)
    {
        float minor = max(1, min(a,b));
        int taps = (int)min(8, ceil(major / minor));
        float lod = log2(max(minor, major / taps));
        float2 stepUv = (a > b ? dx : dy) / taps;
        float4 sum = 0;
        [loop] for (int j = 0; j < taps; ++j)
            sum += Filtered(top, tail, uv + (j + .5 - .5*taps) * stepUv, info, lod, -1);
        result = sum / taps;
    }
    else result = Filtered(top, tail, uv, info, log2(max(1, major)), -1);
    return result;
}

// Project a model-space reflection onto the D3D cube axes. Compute the
// footprint in direction space to avoid mip spikes at face boundaries.
float3 SampleVtfCube(Texture2D top, Texture2D tail, float3 r, float4 info)
{
    float3 mag = abs(r);
    int face;
    float2 uv;
    if (mag.x >= max(mag.y, mag.z))
    {
        face = r.x >= 0 ? 0 : 1;
        uv = float2(r.x >= 0 ? -r.z : r.z, -r.y) / mag.x;
    }
    else if (mag.y >= mag.z)
    {
        face = r.y >= 0 ? 2 : 3;
        uv = float2(r.x, r.y >= 0 ? r.z : -r.z) / mag.y;
    }
    else
    {
        face = r.z >= 0 ? 4 : 5;
        uv = float2(r.z >= 0 ? r.x : -r.x, -r.y) / mag.z;
    }
    float footprint = max(length(ddx(r)), length(ddy(r))) * .5 * info.x;
    return Filtered(top, tail, uv * .5 + .5, info, log2(max(1, footprint)), face).rgb;
}
#endif

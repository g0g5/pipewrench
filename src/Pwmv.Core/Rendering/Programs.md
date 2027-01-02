# PWMV 材质程序接入

`Material.Program` 为区分大小写的无扩展名文件名。基础程序 `unlit` 和 `lit` 都取线性顶点颜色 × Tint × 基础贴图（无贴图时取白色）。`lit` 再乘以模型空间漫反射光照。白模和调试程序由渲染器选择。原始材质名放在 Shader。回退由材质解析方明确选择 Program 和 Blend，未知程序会使本次渲染失败。

在 Pwmv.Core 的 GoldSrc、Source、Preview 或 Rendering 子树内放置全局唯一的 `<Program>.hlsl`。构建自动编译 VSMain 和 PSMain 并嵌入程序集。共享片段用 `.hlsli`。所有程序均可直接 `#include "Scene.hlsli"`。完整布局见该头文件。

| 位置 | 数据 |
|---|---|
| 顶点流 0 | float3 Position、float3 Normal、float4 Tangent、float2 Uv、float4 Color，步长 64。模型空间外侧逆时针，切线 W 为手性 |
| b0 Scene | 行向量 ViewProjection，相机 Eye、CameraRight、CameraUp，表面指向光源的 LightDirection、LightColor，六向 AmbientCube |
| b1 Surface | 线性 Tint，AlphaCutoff，Blend，TextureCount，HasEnvironment |
| b2 | Material.Constants，自定义布局，空或 16 字节整数倍，最大 65536 字节 |
| t0..t14 与 s0..s14 | Material.Textures，紧密 RGBA8，按 Srgb 采样，默认双线性重复寻址。t0 和 s0 已声明为 Albedo、AlbedoSampler |
| t15 和 s15 | Lighting.Environment 六张相同规格正方形纹理，+X、−X、+Y、−Y、+Z、−Z，TextureCube，六面共用过滤方式和 mip 层数，边缘钳制。未指定时 HasEnvironment 为 0 |

VS 与 PS 都能使用上述资源。默认由 PS 返回线性 RGB 和直通 Alpha，输出目标负责 sRGB 编码。调用 Finish 对 Masked 执行裁剪。Alpha 和 Additive 保留深度测试，禁写深度，分别使用 SrcAlpha / InvSrcAlpha 和 SrcAlpha / One。帧背景不透明，读回 Alpha 为 255。各程序可以自行决定贴图 Alpha 的通道含义。

## 纹理采样和编码域输出

`Texture.Rgba` 存放第 0 级。可将后续紧密 RGBA8 数据按级别放入 `Mips`，每级的宽和高分别向下减半，最小为 1，允许提前结束。例如 7×3 的后续两级依次为 3×1 和 1×1。非空 Mips 优先，空 Mips 配合 `GenerateMips = true` 则由 D3D11 自动生成至 1×1。`ClampU` 和 `ClampV` 分别控制两轴边缘钳制，默认重复。Filter 可选 Point、Linear（默认双线性，取最近 mip）、Trilinear 和 Anisotropic（最高 16 倍）。

HL25 使用自动三线性采样时可设 `texture with { GenerateMips = true, Filter = TextureFilter.Trilinear }`。着色器已输出编码域 RGB 时设置 `frame with { EncodedOutput = true }`，textured 模式的几何将直接写入 UNORM 视图并在编码域混合。纹理的 Srgb 仍独立控制输入解码，若需直接采样编码值则设为 false。背景、白模、线框与调试叠加仍使用 sRGB 视图。

## 像素中心、绘制顺序与光照

`SceneFrame.IntegerPixelCenters` 默认关闭。Source 适配器可设为 true 以匹配 D3D9 整数像素中心。此时公共 ViewProjection 将几何和叠加向右、下各移动半个像素，屏幕标记尺寸保持不变。使用 Project 或直接使用 ViewProjection 的着色器均已包含这次补偿。

`SceneFrame.Order` 默认取 `MeshOrder.DepthSorted`。纹理模式先绘制不透明和遮罩网格，再跨网格按三角形中心深度从远到近绘制半透明和加色面。需要保留网格提交顺序的适配器使用 `frame with { Order = MeshOrder.Submission }`，按原始次序提供 Meshes 和每个网格的 Indices。此时加色和半透明面与不透明面可以交错提交，仍保留各自的深度测试和写入规则。白模、线框与叠加层沿用各自的绘制路径。

渲染时优先使用 `RenderRequest.Light`，省略时使用 `SceneFrame.DefaultLight`。每次绘制从同一份配置读取环境光、方向光和环境贴图。两者均为空时，渲染器采用 SP、MP 官方 HLMV 正面静态漫反射截图的拟合值，六个环境光面均为线性 RGB (0.30, 0.30, 0.30)，方向光为单位白光，从表面指向光源的方向是模型空间 +X。

## E 组示例 gold_chrome.hlsl

CPU 可先将顶点光照写入 Color，再由自定义 VS 计算 UV。下例展示如何从 b2 读每次绘制共用的骨骼原点。多原点可拆网格或另行约定顶点属性。此处仅演示绑定。

```hlsl
#include "Scene.hlsli"
cbuffer Chrome : register(b2) { float3 Origin; float Scale; }
PixelInput VSMain(VertexInput v)
{
    PixelInput p = Project(v);
    float3 look = normalize(Eye - Origin);
    float3 right = normalize(cross(CameraUp, look));
    p.Uv = 0.5 + Scale * float2(dot(v.Normal, right), dot(v.Normal, cross(right, look)));
    return p;
}
float4 PSMain(PixelInput p) : SV_Target { return Finish(BaseColor(p)); }
```

## F 组示例 source_half.hlsl

```hlsl
#include "Scene.hlsli"
PixelInput VSMain(VertexInput v) { return Project(v); }
float4 PSMain(PixelInput p) : SV_Target
{
    float4 color = BaseColor(p);
    float3 n = normalize(p.Normal);
    float halfLambert = 0.5 + 0.5 * dot(n, LightDirection);
    color.rgb *= Ambient(n) + LightColor * halfLambert * halfLambert;
    return Finish(color);
}
```

## H 组示例 source_normal.hlsl

传入基础色、线性法线纹理和一个 float4 常量。C# 可用 `MemoryMarshal.AsBytes(new Vector4[] { new(0.1f, 0.1f, 0.1f, 0) }.AsSpan()).ToArray()` 传递常量。Environment 由 RenderRequest.Light 指定。

```hlsl
#include "Scene.hlsli"
Texture2D NormalMap : register(t1);
SamplerState NormalSampler : register(s1);
cbuffer Detail : register(b2) { float4 Reflection; }
PixelInput VSMain(VertexInput v) { return Project(v); }
float4 PSMain(PixelInput p) : SV_Target
{
    float3 n = normalize(p.Normal);
    float3 t = normalize(p.Tangent.xyz);
    float3 b = p.Tangent.w * cross(n, t);
    float3 m = NormalMap.Sample(NormalSampler, p.Uv).rgb * 2 - 1;
    n = normalize(t * m.x + b * m.y + n * m.z);
    float4 color = BaseColor(p);
    color.rgb *= Diffuse(n);
    if (HasEnvironment)
        color.rgb += Reflection.rgb * Environment.Sample(EnvironmentSampler, reflect(normalize(p.Position - Eye), n)).rgb;
    return Finish(color);
}
```

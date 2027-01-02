using System.Numerics;

namespace Pwmv.Core.Contracts;

// Skinned model-space vertices with normalized UVs and tangent handedness in W.
internal readonly record struct Vertex(Vector3 Position, Vector3 Normal, Vector4 Tangent,
    Vector2 Uv, Vector4 Color);

internal enum BlendMode { Opaque, Masked, Alpha, Additive }

internal enum TextureFilter { Point, Linear, Trilinear, Anisotropic }

internal sealed record Texture(int Width, int Height, ReadOnlyMemory<byte> Rgba, bool Srgb)
{
    // Rgba is level zero. Supplied RGBA8 levels take precedence over automatic generation.
    public IReadOnlyList<ReadOnlyMemory<byte>> Mips { get; init; } = [];
    public bool GenerateMips { get; init; }
    public bool ClampU { get; init; }
    public bool ClampV { get; init; }
    public TextureFilter Filter { get; init; } = TextureFilter.Linear;
}

// Shader identifies the source material. Program names the actual GPU program after fallback.
internal sealed record Material(int Index, string Name, string Shader, string Program,
    BlendMode Blend, bool DoubleSided, float AlphaCutoff, Vector4 Tint,
    IReadOnlyList<Texture> Textures, ReadOnlyMemory<byte> Constants,
    IReadOnlyList<string> Unsupported, IReadOnlyList<string> Missing,
    IReadOnlyList<Warning> Warnings);

internal interface IMaterialResolver
{
    Material Resolve(int skinRef, ModelState state, CancellationToken token);
}

internal sealed record DrawMesh(ReadOnlyMemory<Vertex> Vertices, ReadOnlyMemory<int> Indices,
    Material Material);

internal readonly record struct ImageSize(int Width, int Height);

internal sealed record RenderLimits(ImageSize Image, ImageSize Sheet, int MaxCells,
    IReadOnlyList<string> Modes, IReadOnlyList<string> Overlays);

internal sealed record Lighting(IReadOnlyList<Vector3> AmbientCube, Vector3 Direction,
    Vector3 Color, IReadOnlyList<Texture>? Environment = null);

internal sealed record RenderRequest(SceneFrame Frame, Camera Camera, uint Background,
    ImageSize Size, Lighting? Light = null);

// Top-left origin, tightly packed sRGB RGBA8. Ownership passes to the caller.
internal sealed record Pixels(ImageSize Size, ReadOnlyMemory<byte> Rgba);

internal interface IRenderer : IDisposable
{
    RenderLimits Limits { get; }
    Camera Fit(SceneFrame initial, ImageSize size);
    Pixels Render(RenderRequest request, CancellationToken token);
    Pixels Compose(IReadOnlyList<Pixels> cells, int columns, uint background, CancellationToken token);

    // The caller owns the stream and atomically publishes the image.
    void EncodePng(Pixels image, Stream destination, CancellationToken token);
}

internal sealed record ViewerServices(ISceneLoader Loader, Func<IRenderer> CreateRenderer);

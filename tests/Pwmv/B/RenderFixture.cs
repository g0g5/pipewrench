using System.Buffers.Binary;
using System.Numerics;
using System.Reflection;
using Pwmv.Core.Contracts;

namespace Pipewrench.Tests.Pwmv.B;

internal static class RenderFixture
{
    internal const uint Background = 0x133159;
    internal static readonly Camera Front = new(Vector3.Zero, 4, 0, 0, 0, 90);
    internal static readonly Vector4 Red = new(1, 0, 0, 1);
    internal static readonly Vector4 Green = new(0, 1, 0, 1);
    internal static readonly Vector4 Blue = new(0, 0, 1, 1);

    internal static IRenderer Warp()
    {
        var type = typeof(IRenderer).Assembly.GetType("Pwmv.Core.Rendering.SceneRenderer");
        if (type is null) Assert.Fail("Pwmv.Core.Rendering.SceneRenderer is missing.");
        var ctor = type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, [typeof(bool)], null);
        if (ctor is null) Assert.Fail("Expected SceneRenderer(bool useWarp).");
        return Assert.IsAssignableFrom<IRenderer>(ctor.Invoke([true]));
    }

    internal static Material Surface(Vector4 color, string program = "unlit") =>
        new(0, "test", "FixtureShader", program, BlendMode.Opaque, false, .5f, color, [],
            ReadOnlyMemory<byte>.Empty, [], [], []);

    internal static Vertex Point(Vector3 position, float u, float v) =>
        new(position, Vector3.UnitX, new Vector4(0, 1, 0, 1), new(u, v), Vector4.One);

    // From +X, increasing Y moves right and increasing Z moves up. The top-left
    // corner samples the start of row zero. Both triangles face the camera.
    internal static DrawMesh Quad(Material material, Vector3 center = default, float half = 2)
    {
        var y = Vector3.UnitY * half;
        var z = Vector3.UnitZ * half;
        return new(new Vertex[]
        {
            Point(center - y + z, 0, 0), Point(center - y - z, 0, 1),
            Point(center + y - z, 1, 1), Point(center + y + z, 1, 0)
        }, new[] { 0, 1, 2, 0, 2, 3 }, material);
    }

    internal static RenderRequest Shot(params DrawMesh[] meshes)
    {
        ModelState state = new(null, null, null, null, new Dictionary<int, int>(), "textured", []);
        var draws = meshes.Select((mesh, i) => mesh with
        {
            Material = mesh.Material with { Index = i, Name = $"surface{i}" }
        }).ToArray();
        return new(new(state, new([], [], [], []), draws, []), Front, Background, new(128, 96));
    }

    internal static Pixels Draw(this IRenderer renderer, RenderRequest request)
    {
        var pixels = renderer.Render(request, CancellationToken.None);
        Assert.Equal(request.Size, pixels.Size);
        Assert.Equal(request.Size.Width * request.Size.Height * 4, pixels.Rgba.Length);
        return pixels;
    }

    internal static uint Rgb(this Pixels pixels, int x, int y)
    {
        int offset = (y * pixels.Size.Width + x) * 4;
        return BinaryPrimitives.ReadUInt32BigEndian(pixels.Rgba.Span[offset..]) >> 8;
    }

    internal static void Expect(this Pixels pixels, int x, int y, uint expected, int tolerance = 3)
    {
        var actual = pixels.Rgb(x, y);
        for (int shift = 0; shift <= 16; shift += 8)
            Assert.True(Math.Abs((int)(actual >> shift & 255) - (int)(expected >> shift & 255)) <= tolerance,
                $"({x}, {y}) expected #{expected:X6} ±{tolerance}, got #{actual:X6}");
    }
}

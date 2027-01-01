using System.Buffers.Binary;
using System.Numerics;
using System.Reflection;
using Pwmv.Core;
using Pwmv.Core.Contracts;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.B;

public sealed class RendererIntegrationTests
{
    [Fact]
    public void RegistrationCreatesAnOffscreenRendererWithoutOtherSubsystems()
    {
        // Calling Create() would require C and D as well as B.
        var register = typeof(ViewerComposition).GetMethod("RegisterRenderer",
            BindingFlags.Static | BindingFlags.NonPublic);
        if (register is null) Assert.Fail("ViewerComposition.RegisterRenderer has no implementation.");
        object?[] args = [null];
        register.Invoke(null, args);
        var factory = Assert.IsType<Func<IRenderer>>(args[0]);
        using var renderer = factory();
        Assert.Equal("Pwmv.Core.Rendering.SceneRenderer", renderer.GetType().FullName);
        Assert.NotNull(renderer.GetType().GetConstructor(BindingFlags.Instance | BindingFlags.Public |
            BindingFlags.NonPublic, null, Type.EmptyTypes, null));

        // The odd width catches hardware staging pitches larger than a tight row.
        var triangle = new DrawMesh(new Vertex[]
        {
            Point(new Vector3(0, -2, -2), 0, 1), Point(new Vector3(0, 2, -2), 1, 1),
            Point(new Vector3(0, 0, 2), .5f, 0)
        }, new[] { 0, 1, 2 }, Surface(Red));
        var image = renderer.Draw(Shot(triangle) with { Size = new(67, 53) });
        image.Expect(33, 26, 0xff0000);
        image.Expect(21, 39, 0xff0000);
        image.Expect(21, 13, Background);
        image.Expect(66, 52, Background);
    }

    [Fact]
    public void CoreEmbedsCompiledVertexAndPixelPrograms()
    {
        var core = typeof(IRenderer).Assembly;
        var stages = new HashSet<uint>();
        foreach (var name in core.GetManifestResourceNames())
        {
            using var stream = core.GetManifestResourceStream(name)!;
            using var bytes = new MemoryStream();
            stream.CopyTo(bytes);
            var code = bytes.GetBuffer().AsSpan(0, (int)bytes.Length);
            if (!code.StartsWith("DXBC"u8)) continue;
            // DXBC header followed by chunk offsets. The shader version token
            // stores D3D11_SHADER_VERSION_TYPE in its upper 16 bits.
            Assert.Equal(code.Length, ReadInt(code, 24));
            int chunks = ReadInt(code, 28);
            for (int i = 0; i < chunks; i++)
            {
                var chunk = code[ReadInt(code, 32 + 4 * i)..];
                if (chunk.StartsWith("SHDR"u8) || chunk.StartsWith("SHEX"u8))
                    stages.Add(BinaryPrimitives.ReadUInt32LittleEndian(chunk[8..]) >> 16);
            }
        }
        Assert.Contains(1u, stages); // vertex
        Assert.Contains(0u, stages); // pixel
    }

    private static int ReadInt(ReadOnlySpan<byte> bytes, int offset) =>
        BinaryPrimitives.ReadInt32LittleEndian(bytes[offset..]);
}

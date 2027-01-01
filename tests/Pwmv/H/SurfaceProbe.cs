using System.Numerics;
using System.Text;
using Pipewrench.Tests.Pwmv.D;
using Pwmv.Core.Contracts;
using Pwmv.Core.Rendering;
using Pwmv.Core.Source.Materials;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;

namespace Pipewrench.Tests.Pwmv.H;

// Isolate the material on a front-facing plane. Odd viewport dimensions put
// the centre sample on the view axis. The mesh's tangent basis is Y, Z, X.
internal sealed class SurfaceProbe(string baseline = "sdk2013mp") : IDisposable
{
    private readonly ModelSet files = new(ModelSet.Mug, [], ModelSet.SourceContext with { Template = baseline });
    private readonly SceneRenderer renderer = new(useWarp: true);
    private SourceMaterials? materials;
    private int index;
    internal const int Centre = 64;
    internal static readonly Lighting Dark = new(new Vector3[6], Vector3.UnitX, Vector3.Zero);
    internal static readonly Lighting FrontLight = Dark with { Color = Vector3.One };
    internal static readonly Lighting White = Dark with { AmbientCube = Enumerable.Repeat(Vector3.One, 6).ToArray() };

    internal void Image(string name, byte[] bytes) => files.Add($"materials/h/{name}.vtf", bytes);

    internal Material Resolve(string options, string shader = "VertexLitGeneric")
    {
        materials ??= new(files, baseline);
        var name = $"card{++index}";
        files.Add($"materials/h/{name}.vmt", Encoding.UTF8.GetBytes(
            $$"""{{shader}} { "$basetexture" "h/base" {{options}} }"""));
        return materials.Resolve(index, name, ["h"], default);
    }

    internal Pixels Draw(Material surface, Lighting? light, Vector3? normal = null)
    {
        var mesh = Quad(surface);
        if (normal.HasValue)
            mesh = mesh with { Vertices = mesh.Vertices.ToArray().Select(v => v with { Normal = normal.Value }).ToArray() };
        return renderer.Draw(Shot(mesh) with { Light = light, Size = new(129, 129) });
    }

    internal void Check(string options, Lighting? light, uint expected, string shader = "VertexLitGeneric")
    {
        var material = Resolve(options, shader);
        Draw(material, light).Expect(Centre, Centre, expected);
        Assert.Empty(material.Warnings);
        Assert.Empty(material.Unsupported);
    }

    internal static Lighting Cube(byte r, byte g, byte b)
    {
        Texture face = new(1, 1, new byte[] { r, g, b, 255 }, true);
        return Dark with { Environment = Enumerable.Repeat(face, 6).ToArray() };
    }

    // IEC sRGB output from a known linear contribution. Inputs are independent
    // of the production texture decoder, shaders and render target conversion.
    internal static uint Rgb(double r, double g, double b)
    {
        static uint Encode(double c) => (uint)Math.Round(255 * Math.Clamp(
            c <= .0031308 ? 12.92 * c : 1.055 * Math.Pow(c, 1 / 2.4) - .055, 0, 1));
        return Encode(r) << 16 | Encode(g) << 8 | Encode(b);
    }

    public void Dispose()
    {
        renderer.Dispose();
        files.Dispose();
    }
}

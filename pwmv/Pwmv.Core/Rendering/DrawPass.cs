using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Pwmv.Core.Contracts;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using static Pwmv.Core.Rendering.SceneRenderer;

namespace Pwmv.Core.Rendering;

internal sealed class DrawPass(ID3D11Device device, ID3D11DeviceContext context, Pipeline pipeline,
    CameraTransform camera, CancellationToken token) : IDisposable
{
    // Effective static diffuse lighting fitted from SP and MP HLMV captures.
    private static readonly Lighting DefaultLight = new(Enumerable.Repeat(new Vector3(.30f), 6).ToArray(),
        Vector3.UnitX, Vector3.One);

    private readonly Dictionary<ReadOnlyMemory<Vertex>, ID3D11Buffer> vertices = [];
    private readonly Dictionary<Texture, ID3D11ShaderResourceView> textures = [];
    private readonly Dictionary<Material, Bindings> bindings = new(ReferenceEqualityComparer.Instance);
    private bool hasEnvironment;
    private uint boundTextures;

    // Matches b1 in Scene.hlsli. b2 is optional and owned by the named shader.
    private readonly record struct Surface(Vector4 Tint, float Cutoff, BlendMode Blend, int Textures, int Environment);
    private sealed record Bindings(ID3D11Buffer Surface, ID3D11Buffer? Constants);

    internal void DrawGeometry(RenderRequest request)
    {
        var frame = request.Frame;
        var light = request.Light ?? frame.DefaultLight ?? DefaultLight;
        using var scene = SceneBuffer(light, camera.RasterProjection(request.Size, frame.IntegerPixelCenters));
        BindBuffer(0, scene);
        if (light.Environment is { Count: > 0 } faces)
        {
            using var cube = Upload(faces, true);
            pipeline.BindTexture(15, cube, faces[0]);
            hasEnvironment = true;
        }
        context.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);

        string mode = frame.State.Mode;
        if (mode == "wireframe") return;
        bool sortTransparent = mode == "textured" && frame.Order == MeshOrder.DepthSorted;
        foreach (var mesh in frame.Meshes)
        {
            if (mesh.Indices.IsEmpty || (sortTransparent && Transparent(mesh))) continue;
            DrawMesh(mesh, mode);
        }
        if (sortTransparent) DrawTransparent(frame.Meshes);
    }

    internal void DrawOverlays(RenderRequest request)
    {
        var frame = request.Frame;
        if (frame.State.Mode == "wireframe" || frame.State.Overlay.Contains("wireframe"))
            foreach (var mesh in frame.Meshes)
                if (!mesh.Indices.IsEmpty) DrawMesh(mesh, "wireframe");

        var lines = Overlays.Create(frame, camera, request.Size, token);
        if (lines.Count == 0) return;
        pipeline.Bind("debug", true, BlendMode.Opaque, lines: true);
        context.IASetPrimitiveTopology(PrimitiveTopology.LineList);
        using var buffer = device.CreateBuffer<Vertex>(CollectionsMarshal.AsSpan(lines), BindFlags.VertexBuffer);
        context.IASetVertexBuffer(0, buffer, (uint)Unsafe.SizeOf<Vertex>());
        context.Draw((uint)lines.Count, 0);
    }

    private ID3D11Buffer SceneBuffer(Lighting light, Matrix4x4 projection)
    {
        if (light.AmbientCube.Count != 6 || !Finite(light.Color) || !Finite(light.Direction) ||
            light.AmbientCube.Any(v => !Finite(v)))
            throw Failed("Lighting requires six finite ambient colors, a direction and a color.");
        Vector3 direction = light.Direction == Vector3.Zero ? Vector3.Zero : Vector3.Normalize(light.Direction);

        // b0 consists of four matrix rows, five vectors and six ambient cube faces.
        Span<Vector4> data = stackalloc Vector4[15];
        MemoryMarshal.Cast<Vector4, Matrix4x4>(data)[0] = projection;
        data[4] = new(camera.Eye, 0);
        data[5] = new(camera.Right, 0);
        data[6] = new(camera.Up, 0);
        data[7] = new(direction, 0);
        data[8] = new(light.Color, 0);
        for (int i = 0; i < 6; i++) data[9 + i] = new(light.AmbientCube[i], 0);
        return device.CreateBuffer(data, BindFlags.ConstantBuffer);
    }

    private void DrawMesh(DrawMesh mesh, string mode)
    {
        token.ThrowIfCancellationRequested();
        BindVertices(mesh);
        using var indices = device.CreateBuffer(mesh.Indices.Span, BindFlags.IndexBuffer);
        context.IASetIndexBuffer(indices, Format.R32_UInt, 0);
        if (mode == "textured") BindMaterial(mesh.Material);
        else pipeline.Bind(mode, mesh.Material.DoubleSided, BlendMode.Opaque, wire: mode == "wireframe");
        context.DrawIndexed((uint)mesh.Indices.Length, 0, 0);
    }

    private void BindVertices(DrawMesh mesh)
    {
        if (!vertices.TryGetValue(mesh.Vertices, out var buffer))
        {
            buffer = device.CreateBuffer(mesh.Vertices.Span, BindFlags.VertexBuffer);
            vertices.Add(mesh.Vertices, buffer);
        }
        context.IASetVertexBuffer(0, buffer, (uint)Unsafe.SizeOf<Vertex>());
    }

    private static bool Transparent(DrawMesh mesh) => mesh.Material.Blend is BlendMode.Alpha or BlendMode.Additive;

    private readonly record struct Triangle(float Depth, int Mesh, int Offset);

    private void DrawTransparent(IReadOnlyList<DrawMesh> meshes)
    {
        // Sort across mesh boundaries. Preserve input order on ties, then batch
        // adjacent triangles from the same mesh into one indexed draw.
        List<Triangle> triangles = [];
        for (int m = 0; m < meshes.Count; m++)
        {
            var mesh = meshes[m];
            if (!Transparent(mesh)) continue;
            var index = mesh.Indices.Span;
            var v = mesh.Vertices.Span;
            for (int i = 0; i < index.Length; i += 3)
            {
                if ((i & 4095) == 0) token.ThrowIfCancellationRequested();
                var sum = v[index[i]].Position + v[index[i + 1]].Position + v[index[i + 2]].Position;
                triangles.Add(new(Vector3.Dot(sum, camera.Back), m, i));
            }
        }
        if (triangles.Count == 0) return;
        triangles.Sort(static (a, b) =>
        {
            int order = a.Depth.CompareTo(b.Depth);
            if (order != 0) return order;
            return a.Mesh != b.Mesh ? a.Mesh.CompareTo(b.Mesh) : a.Offset.CompareTo(b.Offset);
        });
        token.ThrowIfCancellationRequested();
        int[] sorted = new int[checked(triangles.Count * 3)];
        for (int i = 0; i < triangles.Count; i++)
        {
            var t = triangles[i];
            meshes[t.Mesh].Indices.Span.Slice(t.Offset, 3).CopyTo(sorted.AsSpan(3 * i));
        }
        using var indices = device.CreateBuffer(sorted, BindFlags.IndexBuffer);
        context.IASetIndexBuffer(indices, Format.R32_UInt, 0);
        for (int start = 0; start < triangles.Count;)
        {
            token.ThrowIfCancellationRequested();
            int m = triangles[start].Mesh;
            int end = start + 1;
            while (end < triangles.Count && triangles[end].Mesh == m) end++;
            BindVertices(meshes[m]);
            BindMaterial(meshes[m].Material);
            context.DrawIndexed((uint)((end - start) * 3), (uint)(start * 3), 0);
            start = end;
        }
    }

    private void BindMaterial(Material material)
    {
        pipeline.Bind(material.Program, material.DoubleSided, material.Blend);
        if (!bindings.TryGetValue(material, out var buffers))
        {
            if (material.Textures.Count > 15 || material.Constants.Length > 65536 ||
                material.Constants.Length % 16 != 0 || !float.IsFinite(material.AlphaCutoff) || !Finite(material.Tint))
                throw Failed($"Invalid material parameters for '{material.Name}'.");
            Surface surface = new(material.Tint, material.AlphaCutoff, material.Blend, material.Textures.Count,
                hasEnvironment ? 1 : 0);
            var common = device.CreateBuffer<Surface>([surface], BindFlags.ConstantBuffer);
            try
            {
                var constants = material.Constants.IsEmpty ? null :
                    device.CreateBuffer(material.Constants.Span, BindFlags.ConstantBuffer);
                buffers = new(common, constants);
                bindings.Add(material, buffers);
            }
            catch { common.Dispose(); throw; }
        }
        BindBuffer(1, buffers.Surface);
        if (buffers.Constants != null) BindBuffer(2, buffers.Constants);
        else
        {
            context.VSUnsetConstantBuffer(2);
            context.PSUnsetConstantBuffer(2);
        }

        uint count = (uint)material.Textures.Count;
        if (count < boundTextures)
        {
            context.VSUnsetShaderResources(count, boundTextures - count);
            context.PSUnsetShaderResources(count, boundTextures - count);
        }
        for (int i = 0; i < count; i++)
        {
            var texture = material.Textures[i];
            if (!textures.TryGetValue(texture, out var view))
                textures.Add(texture, view = Upload([texture], false));
            pipeline.BindTexture((uint)i, view, texture);
        }
        boundTextures = count;
    }

    private void BindBuffer(uint slot, ID3D11Buffer buffer)
    {
        context.VSSetConstantBuffer(slot, buffer);
        context.PSSetConstantBuffer(slot, buffer);
    }

    private ID3D11ShaderResourceView Upload(IReadOnlyList<Texture> faces, bool cube)
    {
        token.ThrowIfCancellationRequested();
        var first = faces[0];
        if (cube && (faces.Count != 6 || first.Width != first.Height))
            throw Failed("Environment requires six square faces.");
        Images.CheckSize(new(first.Width, first.Height), new(16384, 16384));
        int maxLevels = 1 + BitOperations.Log2((uint)Math.Max(first.Width, first.Height));
        if (first.Mips.Count >= maxLevels) throw Failed("Too many mip levels for this texture.");
        bool generate = first.GenerateMips && first.Mips.Count == 0 && maxLevels > 1;
        int levels = generate ? maxLevels : 1 + first.Mips.Count;
        foreach (var face in faces)
        {
            if (face.Width != first.Width || face.Height != first.Height || face.Srgb != first.Srgb ||
                face.Rgba.Length != first.Width * first.Height * 4)
                throw Failed("Invalid RGBA texture size or format.");
            if (face.Mips.Count != first.Mips.Count || face.GenerateMips != first.GenerateMips ||
                face.Filter != first.Filter)
                throw Failed("Environment faces must share mip and filtering settings.");
            for (int level = 1; level <= face.Mips.Count; level++)
            {
                int width = Math.Max(1, first.Width >> level);
                int height = Math.Max(1, first.Height >> level);
                if (face.Mips[level - 1].Length != width * height * 4)
                    throw Failed($"Invalid RGBA mip level {level}. Expected {width}x{height} texels.");
            }
        }

        var format = first.Srgb ? Format.R8G8B8A8_UNorm_SRgb : Format.R8G8B8A8_UNorm;
        var description = new Texture2DDescription(format, (uint)first.Width, (uint)first.Height,
            (uint)faces.Count, (uint)levels, BindFlags.ShaderResource);
        if (cube) description.MiscFlags = ResourceOptionFlags.TextureCube;
        if (generate)
        {
            description.BindFlags |= BindFlags.RenderTarget;
            description.MiscFlags |= ResourceOptionFlags.GenerateMips;
        }
        using var image = device.CreateTexture2D(description);
        for (int i = 0; i < faces.Count; i++)
        {
            var face = faces[i];
            for (int level = 0; level <= face.Mips.Count; level++)
            {
                token.ThrowIfCancellationRequested();
                var data = level == 0 ? face.Rgba : face.Mips[level - 1];
                int stride = Math.Max(1, face.Width >> level) * 4;
                context.UpdateSubresource(data.Span, image, (uint)(i * levels + level), (uint)stride);
            }
        }
        var view = cube ? device.CreateShaderResourceView(image,
            new ShaderResourceViewDescription(image, ShaderResourceViewDimension.TextureCube, format, 0, (uint)levels))
            : device.CreateShaderResourceView(image);
        if (generate) context.GenerateMips(view);
        return view;
    }

    public void Dispose()
    {
        foreach (var buffer in vertices.Values) buffer.Dispose();
        foreach (var texture in textures.Values) texture.Dispose();
        foreach (var pair in bindings.Values)
        {
            pair.Surface.Dispose();
            pair.Constants?.Dispose();
        }
    }
}

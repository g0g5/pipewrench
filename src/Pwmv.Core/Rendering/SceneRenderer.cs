using System.Numerics;
using System.Runtime.InteropServices;
using Pwmv.Core.Contracts;
using SharpGen.Runtime;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using Vortice.Mathematics;

namespace Pwmv.Core.Rendering;

// A session owns one renderer and serializes access to its immediate context.
internal sealed class SceneRenderer : IRenderer
{
    private readonly ID3D11Device device;
    private readonly ID3D11DeviceContext context;
    private readonly Pipeline pipeline;
    private bool disposed;

    public RenderLimits Limits { get; } = new(new(4096, 4096), new(8192, 8192), 64,
        ["textured", "untextured", "wireframe"], ["wireframe", "bones", "attachments", "hitboxes"]);

    internal SceneRenderer() : this(false) { }

    internal SceneRenderer(bool useWarp)
    {
        try
        {
            var drivers = useWarp ? new[] { DriverType.Warp } : [DriverType.Hardware, DriverType.Warp];
            List<string> errors = [];
            foreach (var driver in drivers)
            {
                var result = D3D11.D3D11CreateDevice(null, driver, DeviceCreationFlags.BgraSupport,
                    [FeatureLevel.Level_11_1, FeatureLevel.Level_11_0],
                    out var d, out _, out var c);
                if (result.Failure)
                {
                    errors.Add($"{driver} 0x{result.Code:X8}");
                    continue;
                }

                device = d;
                context = c;
                try
                {
                    pipeline = new Pipeline(device, context);
                    return;
                }
                catch
                {
                    context.Dispose();
                    device.Dispose();
                    throw;
                }
            }
            throw Unavailable(string.Join(", ", errors));
        }
        catch (Exception ex) when (ex is SharpGenException or DllNotFoundException or EntryPointNotFoundException)
        {
            throw Unavailable(ex.Message);
        }
    }

    internal string AdapterName
    {
        get
        {
            using var dxgi = device.QueryInterface<IDXGIDevice>();
            using var adapter = dxgi.GetAdapter();
            return adapter.Description.Description;
        }
    }

    public Camera Fit(SceneFrame initial, ImageSize size)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        Images.CheckSize(size, Limits.Image);
        return CameraTransform.Fit(initial, size);
    }

    public Pixels Render(RenderRequest request, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        token.ThrowIfCancellationRequested();
        Images.CheckSize(request.Size, Limits.Image);
        var camera = CameraTransform.Create(request.Camera, request.Size);
        var state = request.Frame.State;
        if (!Limits.Modes.Contains(state.Mode)) throw Unsupported("mode", state.Mode);
        foreach (var overlay in state.Overlay)
            if (!Limits.Overlays.Contains(overlay)) throw Unsupported("overlay", overlay);
        foreach (var mesh in request.Frame.Meshes) ValidateGeometry(mesh, token);

        try
        {
            return RenderTarget(request, camera, token);
        }
        catch (SharpGenException ex)
        {
            throw Failed($"D3D11 rendering failed. {ex.Message}");
        }
    }

    private Pixels RenderTarget(RenderRequest request, CameraTransform camera, CancellationToken token)
    {
        var (width, height) = request.Size;
        // A typeless resource lets encoded geometry and linear overlays share the same pixels.
        bool encoded = request.Frame.EncodedOutput && request.Frame.State.Mode == "textured";
        var target = new Texture2DDescription(encoded ? Format.R8G8B8A8_Typeless : Format.R8G8B8A8_UNorm_SRgb,
            (uint)width, (uint)height, 1, 1, BindFlags.RenderTarget);
        using var color = device.CreateTexture2D(target);
        using var srgb = device.CreateRenderTargetView(color, new RenderTargetViewDescription(color,
            RenderTargetViewDimension.Texture2D, Format.R8G8B8A8_UNorm_SRgb));
        using var unorm = encoded ? device.CreateRenderTargetView(color, new RenderTargetViewDescription(color,
            RenderTargetViewDimension.Texture2D, Format.R8G8B8A8_UNorm)) : null;
        using var depth = device.CreateTexture2D(new Texture2DDescription(Format.D32_Float,
            (uint)width, (uint)height, 1, 1, BindFlags.DepthStencil));
        using var dsv = device.CreateDepthStencilView(depth);
        uint bg = request.Background;
        context.ClearRenderTargetView(srgb, new Color4(Linear(bg >> 16), Linear(bg >> 8), Linear(bg), 1));
        context.ClearDepthStencilView(dsv, DepthStencilClearFlags.Depth, 0, 0);
        try
        {
            context.OMSetRenderTargets(unorm ?? srgb, dsv);
            context.RSSetViewport(0, 0, width, height);
            using var pass = new DrawPass(device, context, pipeline, camera, token);
            pass.DrawGeometry(request);
            if (unorm != null) context.OMSetRenderTargets(srgb, dsv);
            pass.DrawOverlays(request);
        }
        finally
        {
            // Unbind the target before readback and release all frame references, even on cancellation.
            context.ClearState();
        }
        token.ThrowIfCancellationRequested();

        target.BindFlags = BindFlags.None;
        target.Usage = ResourceUsage.Staging;
        target.CPUAccessFlags = CpuAccessFlags.Read;
        using var staging = device.CreateTexture2D(target);
        context.CopyResource(staging, color);
        int stride = width * 4;
        byte[] image = new byte[height * stride];
        var map = context.Map(staging, 0, MapMode.Read, Vortice.Direct3D11.MapFlags.None);
        try
        {
            for (int y = 0; y < height; y++)
            {
                token.ThrowIfCancellationRequested();
                Marshal.Copy(map.DataPointer + checked((int)(y * map.RowPitch)), image, y * stride, stride);
            }
        }
        finally { context.Unmap(staging, 0); }
        return new(request.Size, image);
    }

    private static float Linear(uint channel)
    {
        float s = (channel & 255) / 255f;
        return s <= .04045f ? s / 12.92f : MathF.Pow((s + .055f) / 1.055f, 2.4f);
    }

    public Pixels Compose(IReadOnlyList<Pixels> cells, int columns, uint background, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        return Images.Compose(cells, columns, background, Limits, token);
    }

    public void EncodePng(Pixels image, Stream destination, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        try { Images.EncodePng(image, destination, Limits.Sheet, token); }
        catch (IOException ex) { throw new ViewerException(new("output_failed", ex.Message, Stage: "encode")); }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        pipeline.Dispose();
        context.Dispose();
        device.Dispose();
    }

    internal static void ValidateGeometry(DrawMesh mesh, CancellationToken token)
    {
        if (mesh.Indices.Length % 3 != 0) throw Failed("Incomplete triangle.");
        var vertices = mesh.Vertices.Span;
        var indices = mesh.Indices.Span;
        for (int i = 0; i < indices.Length; i++)
        {
            if ((i & 4095) == 0) token.ThrowIfCancellationRequested();
            int index = indices[i];
            if ((uint)index >= (uint)vertices.Length) throw Failed($"Vertex index {index} is out of range.");
            ref readonly var v = ref vertices[index];
            if (!Finite(v.Position) || !Finite(v.Normal) || !Finite(v.Color) ||
                !Finite(v.Tangent) || !float.IsFinite(v.Uv.X) || !float.IsFinite(v.Uv.Y))
                throw Failed($"Non-finite vertex data at index {index}.");
        }
    }

    internal static bool Finite(Vector3 v) =>
        float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);

    internal static bool Finite(Vector4 v) =>
        float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z) && float.IsFinite(v.W);

    internal static ViewerException Failed(string message) => new(new("render_failed", message, Stage: "render"));

    private static ViewerException Unavailable(string message) =>
        new(new("backend_unavailable", $"D3D11 unavailable. {message}", Stage: "open"));

    internal static ViewerException Unsupported(string field, string name, string reason = "backend_unsupported") =>
        new(new("unsupported_feature", $"Unsupported {field} '{name}'.", Field: field, Reason: reason));
}

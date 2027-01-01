using Pwmv.Core.Contracts;
using Vortice.Direct3D11;
using Vortice.DXGI;
using static Pwmv.Core.Rendering.SceneRenderer;

namespace Pwmv.Core.Rendering;

// Shaders and fixed-function states live for the session. Frame buffers and
// texture views have a separate, shorter lifetime in DrawPass.
internal sealed class Pipeline(ID3D11Device device, ID3D11DeviceContext context) : IDisposable
{
    private sealed record Program(ID3D11VertexShader Vertex, ID3D11PixelShader Pixel, ID3D11InputLayout Layout);

    private readonly Dictionary<string, Program> programs = new(StringComparer.Ordinal);
    private readonly Dictionary<(bool DoubleSided, bool Wire), ID3D11RasterizerState> rasterizers = [];
    private readonly Dictionary<BlendMode, ID3D11BlendState> blends = [];
    private readonly Dictionary<DepthWriteMask, ID3D11DepthStencilState> depths = [];
    private ID3D11DepthStencilState? noDepth;
    private readonly Dictionary<(TextureFilter Filter, bool ClampU, bool ClampV), ID3D11SamplerState> samplers = [];

    internal void Bind(string name, bool doubleSided, BlendMode blend, bool wire = false, bool lines = false)
    {
        if (!programs.TryGetValue(name, out var program))
            programs.Add(name, program = Load(name));
        context.IASetInputLayout(program.Layout);
        context.VSSetShader(program.Vertex);
        context.PSSetShader(program.Pixel);

        if (!rasterizers.TryGetValue((doubleSided, wire), out var rasterizer))
        {
            var raster = new RasterizerDescription(doubleSided ? CullMode.None : CullMode.Back,
                wire ? FillMode.Wireframe : FillMode.Solid)
            {
                FrontCounterClockwise = true,
                // Pull the line slightly towards the eye on a reverse-Z surface.
                DepthBias = wire ? 2 : 0,
                SlopeScaledDepthBias = wire ? 1 : 0
            };
            rasterizers.Add((doubleSided, wire), rasterizer = device.CreateRasterizerState(raster));
        }
        context.RSSetState(rasterizer);

        if (!blends.TryGetValue(blend, out var state))
        {
            var description = blend switch
            {
                BlendMode.Opaque or BlendMode.Masked => BlendDescription.Opaque,
                BlendMode.Alpha => BlendDescription.NonPremultiplied,
                BlendMode.Additive => BlendDescription.Additive,
                _ => throw Failed($"Unknown blend mode {blend}.")
            };
            // The composited image always has an opaque background.
            description.RenderTarget[0].RenderTargetWriteMask = ColorWriteEnable.Red |
                ColorWriteEnable.Green | ColorWriteEnable.Blue;
            blends.Add(blend, state = device.CreateBlendState(description));
        }
        context.OMSetBlendState(state);

        var write = blend is BlendMode.Alpha or BlendMode.Additive ? DepthWriteMask.Zero : DepthWriteMask.All;
        if (!depths.TryGetValue(write, out var depth))
        {
            var description = new DepthStencilDescription(true, write, ComparisonFunction.GreaterEqual);
            depths.Add(write, depth = device.CreateDepthStencilState(description));
        }
        if (lines) depth = noDepth ??= device.CreateDepthStencilState(DepthStencilDescription.None);
        context.OMSetDepthStencilState(depth);
    }

    internal void BindTexture(uint slot, ID3D11ShaderResourceView view, Texture texture)
    {
        // The environment cube always clamps. Material slots address U and V independently.
        var key = (texture.Filter, ClampU: slot == 15 || texture.ClampU, ClampV: slot == 15 || texture.ClampV);
        if (!samplers.TryGetValue(key, out var sampler))
        {
            var description = SamplerDescription.LinearClamp;
            description.AddressU = key.ClampU ? TextureAddressMode.Clamp : TextureAddressMode.Wrap;
            description.AddressV = key.ClampV ? TextureAddressMode.Clamp : TextureAddressMode.Wrap;
            description.Filter = key.Filter switch
            {
                TextureFilter.Point => Filter.MinMagMipPoint,
                TextureFilter.Linear => Filter.MinMagLinearMipPoint,
                TextureFilter.Trilinear => Filter.MinMagMipLinear,
                TextureFilter.Anisotropic => Filter.Anisotropic,
                _ => throw Failed($"Unknown texture filter {key.Filter}.")
            };
            description.MaxAnisotropy = key.Filter == TextureFilter.Anisotropic ? 16u : 1u;
            samplers.Add(key, sampler = device.CreateSamplerState(description));
        }
        context.VSSetShaderResource(slot, view);
        context.PSSetShaderResource(slot, view);
        context.VSSetSampler(slot, sampler);
        context.PSSetSampler(slot, sampler);
    }

    private Program Load(string name)
    {
        var vs = Read("vs");
        var ps = Read("ps");
        var vertex = device.CreateVertexShader(vs);
        try
        {
            var pixel = device.CreatePixelShader(ps);
            try
            {
                var layout = device.CreateInputLayout([
                    new("POSITION", 0, Format.R32G32B32_Float, 0, 0),
                    new("NORMAL", 0, Format.R32G32B32_Float, 12, 0),
                    new("TANGENT", 0, Format.R32G32B32A32_Float, 24, 0),
                    new("TEXCOORD", 0, Format.R32G32_Float, 40, 0),
                    new("COLOR", 0, Format.R32G32B32A32_Float, 48, 0)
                ], vs);
                return new(vertex, pixel, layout);
            }
            catch { pixel.Dispose(); throw; }
        }
        catch { vertex.Dispose(); throw; }

        byte[] Read(string stage)
        {
            using var stream = typeof(Pipeline).Assembly.GetManifestResourceStream($"pwmv.{name}.{stage}.cso")
                ?? throw Failed($"No compiled {stage} shader for '{name}'.");
            byte[] code = new byte[stream.Length];
            stream.ReadExactly(code);
            return code;
        }
    }

    public void Dispose()
    {
        foreach (var program in programs.Values)
        {
            program.Layout.Dispose();
            program.Vertex.Dispose();
            program.Pixel.Dispose();
        }
        foreach (var state in rasterizers.Values) state.Dispose();
        foreach (var state in blends.Values) state.Dispose();
        foreach (var state in depths.Values) state.Dispose();
        noDepth?.Dispose();
        foreach (var sampler in samplers.Values) sampler.Dispose();
    }
}

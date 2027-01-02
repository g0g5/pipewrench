using System.Text.Json;
using Pwmv.Core.Contracts;

namespace Pwmv.Tests.Cli;

// A spy for the viewer's render boundary. The published payload is a trace of the calls made
// by the server, not a PNG fixture. WarpTests checks actual pixels through B's renderer.
internal sealed class RecordingRenderer(string root) : IRenderer
{
    private readonly Dictionary<Pixels, object> calls = [];
    private int renderCount;
    public RenderLimits Limits { get; } = new(new(1100, 1050), new(1600, 1400), 6,
        ["textured", "untextured", "wireframe"], ["wireframe", "bones", "attachments"]);

    public Camera Fit(SceneFrame initial, ImageSize size)
    {
        File.AppendAllText(Path.Combine(root, "fit"), $"{size.Width}x{size.Height}\n");
        return new(new(0, 1, 2), 8, -45, 35.264, 0);
    }

    private void Gate(string stage, CancellationToken token)
    {
        string gate = Path.Combine(root, "hold-" + stage);
        if (!File.Exists(gate)) return;
        File.WriteAllText(Path.Combine(root, "entered-" + stage), "");
        while (File.Exists(gate))
        {
            // An encoder may finish normally after observing a concurrent cancellation.
            // The caller must still check its token immediately before replacing the file.
            if (stage == "encode" && token.IsCancellationRequested) return;
            token.ThrowIfCancellationRequested();
            Thread.Sleep(10);
        }
    }

    public Pixels Render(RenderRequest request, CancellationToken token)
    {
        int call = Interlocked.Increment(ref renderCount);
        File.AppendAllText(Path.Combine(root, "renders"), $"{call}\n");
        Gate("render", token);
        if (File.Exists(Path.Combine(root, $"fail-render-{call}")))
            throw new ViewerException(new("render_failed", "Draw failed", Stage: "render"));
        var c = request.Camera;
        var s = request.Frame.State;
        return Record(request.Size, new { c.Yaw, c.Pitch, c.Roll, c.Distance, c.Fov, c.Projection,
            target = new[] { c.Target.X, c.Target.Y, c.Target.Z }, request.Background,
            s.Frame, s.Skin, s.Sequence, s.Bodygroups, s.Mode, s.Overlay });
    }

    public Pixels Compose(IReadOnlyList<Pixels> cells, int columns, uint background, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var size = cells[0].Size;
        int rows = (cells.Count + columns - 1) / columns;
        return Record(new(size.Width * columns, size.Height * rows),
            new { columns, background, calls = cells.Select(cell => calls[cell]).ToArray() });
    }

    private Pixels Record(ImageSize size, object data)
    {
        var pixels = new Pixels(size, new byte[checked(size.Width * size.Height * 4)]);
        calls.Add(pixels, data);
        return pixels;
    }

    public void EncodePng(Pixels image, Stream destination, CancellationToken token)
    {
        JsonSerializer.Serialize(destination, calls[image]);
        destination.Flush();
        calls.Clear();
        if (File.Exists(Path.Combine(root, "fail-encode")))
            throw new ViewerException(new("output_failed", "Encoder failed", Stage: "encode"));
        Gate("encode", token);
    }

    public void Dispose()
    {
        Gate("dispose", CancellationToken.None);
        File.WriteAllText(Path.Combine(root, "renderer-disposed"), "");
    }
}

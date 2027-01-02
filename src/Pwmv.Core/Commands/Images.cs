using System.Text.Json.Nodes;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Commands;

internal static class Images
{
    internal static readonly ImageSize Default = new(1024, 1024);

    internal static string OutputPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw Check.Invalid("output");
        try { path = Path.GetFullPath(path); }
        catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException)
        {
            throw Check.Invalid("output", ex.Message);
        }
        if (!Path.GetExtension(path).Equals(".png", StringComparison.OrdinalIgnoreCase)
            || path.AsSpan(Path.GetPathRoot(path)!.Length).Contains(':'))
            throw Check.Invalid("output", "The output path must end in .png.");
        return path;
    }

    internal static void Validate(ImageSize size, ImageSize limit)
    {
        if (size.Width < 1 || size.Width > limit.Width)
            throw Check.Invalid("width", $"Width must be in 1..{limit.Width}.", 1, limit.Width);
        if (size.Height < 1 || size.Height > limit.Height)
            throw Check.Invalid("height", $"Height must be in 1..{limit.Height}.", 1, limit.Height);
    }

    internal static Pixels Sheet(Command command, ViewState view, SceneFrame frame, IScene scene,
        Capabilities caps, IRenderer renderer, JsonObject result, CancellationToken token)
    {
        var limits = renderer.Limits;
        var samples = command.Samples!;
        int count = samples.Length;
        if (count < 1 || count > limits.MaxCells)
            throw Check.Invalid(command.Axis!, $"Expected 1..{limits.MaxCells} cells.", 1, limits.MaxCells);
        ImageSize size = command.Size ?? new(512, 512);
        Validate(size, limits.Image);
        int columns = command.Columns ?? (int)Math.Ceiling(Math.Sqrt(count));
        if (columns < 1 || columns > limits.MaxCells)
            throw Check.Invalid("columns", $"Expected 1..{limits.MaxCells} columns.", 1, limits.MaxCells);
        int rows = (count - 1) / columns + 1;
        if ((long)columns * size.Width > limits.Sheet.Width || (long)rows * size.Height > limits.Sheet.Height)
            throw Check.Invalid("size", $"Sheet exceeds {limits.Sheet.Width}x{limits.Sheet.Height}.");
        JsonArray cells = [];
        var candidates = new ViewState[count];
        for (int i = 0; i < count; i++)
        {
            string sample = samples[i];
            JsonNode value;
            switch (command.Axis)
            {
                case "views":
                    candidates[i] = view with { Camera = Settings.Preset(view.Camera, sample) };
                    value = sample;
                    break;
                case "frames":
                    double position = Settings.Frame(Check.Number(sample, "frames"), caps.LastFrame(view.Model));
                    candidates[i] = view with { Model = view.Model with { Frame = position } };
                    value = position;
                    break;
                case "skins":
                    int id = caps.Resolve("skin", sample, caps.Catalog.Skins);
                    candidates[i] = view with { Model = view.Model with { Skin = id } };
                    value = id;
                    break;
                default:
                    throw Check.Invalid("sheet");
            }
            cells.Add((JsonNode)new JsonObject
            {
                ["index"] = i, ["value"] = value, ["x"] = i % columns * size.Width, ["y"] = i / columns * size.Height,
                ["width"] = size.Width, ["height"] = size.Height
            });
        }

        // Retain the committed pose for queries. Only cell-local frames reach the renderer.
        List<Pixels> images = new(count);
        var warnings = new WarningSummary();
        foreach (var cell in candidates)
        {
            token.ThrowIfCancellationRequested();
            var sampled = cell.Model == view.Model ? frame : scene.Evaluate(cell.Model, token);
            warnings.Add(sampled);
            images.Add(renderer.Render(new(sampled, cell.Camera, cell.Background, size), token));
        }
        result["warnings"] = warnings.ToJson(scene.Info);
        result["cells"] = cells;
        result["axis"] = command.Axis;
        return renderer.Compose(images, columns, view.Background, token);
    }

    internal static void Publish(string path, IRenderer renderer, Pixels image, bool overwrite,
        CancellationToken token)
    {
        string directory = Path.GetDirectoryName(path)!;
        string temporary = Path.Combine(directory, $".pwmv-{Guid.NewGuid():N}.tmp");
        bool created = false;
        string stage = "output";
        try
        {
            Directory.CreateDirectory(directory);
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                stage = "encode";
                renderer.EncodePng(image, stream, token);
                if (stream.Length == 0) throw new IOException("The PNG encoder produced no data.");
            }
            stage = "publish";
            token.ThrowIfCancellationRequested();
            File.Move(temporary, path, overwrite);
            created = false;
        }
        catch (Exception ex) when (ex is not (ViewerException or OperationCanceledException))
        {
            throw new ViewerException(new("output_failed", ex.Message, Path: path, Stage: stage));
        }
        finally
        {
            if (created) File.Delete(temporary);
        }
    }
}

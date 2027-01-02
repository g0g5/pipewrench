using Pwmv.Core.Commands;
using Pwmv.Core.Contracts;

namespace Pwmv.Core;

// One owner serializes operations on the scene and the renderer's immediate context.
// A candidate is private to the operation until Commit publishes its optional image.
internal sealed class ViewEngine : IDisposable
{
    internal sealed record Snapshot(long Revision, ViewState View, SceneFrame Frame)
    {
        internal WarningSummary Warnings()
        {
            var warnings = new WarningSummary();
            warnings.Add(Frame);
            return warnings;
        }
    }

    internal sealed record Output(string Path, Pixels Pixels, bool Overwrite = true);

    private Snapshot? current;
    internal Snapshot Current => current ?? throw new InvalidOperationException("No model is open.");
    internal long Revision => current?.Revision ?? 0;
    internal ViewState Initial { get; private set; } = null!;
    internal IScene Scene { get; private set; } = null!;
    internal IRenderer Renderer { get; private set; } = null!;
    internal bool Closed { get; private set; }
    internal string Stage { get; set; } = "validate";

    internal Capabilities Describe(ModelState model) => new(Scene.Describe(model), Renderer.Limits, Initial);

    internal Snapshot Open(OpenRequest request, Func<ViewerServices> create, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(request.Input)) throw Check.Invalid("input");
        Stage = "open";
        var services = create();
        Stage = "load";
        Scene = services.Loader.Load(request, token);
        Stage = "backend";
        Renderer = services.CreateRenderer();
        Images.Validate(Images.Default, Renderer.Limits.Image);
        Stage = "evaluate";
        var frame = Scene.Evaluate(Scene.Initial, token);
        Initial = new(Scene.Initial, Renderer.Fit(frame, Images.Default));
        return new(1, Initial, frame);
    }

    internal Snapshot Evaluate(ViewState view, CancellationToken token)
    {
        if (view.Model.Frame is double position)
            Settings.Frame(position, Describe(view.Model).LastFrame(view.Model));
        Stage = "evaluate";
        return new(checked(Revision + 1), view, Scene.Evaluate(view.Model, token));
    }

    internal Pixels Render(Snapshot candidate, ImageSize size, CancellationToken token)
    {
        Stage = "render";
        Images.Validate(size, Renderer.Limits.Image);
        return Renderer.Render(new(candidate.Frame, candidate.View.Camera, candidate.View.Background, size), token);
    }

    internal void Commit(Snapshot candidate, CancellationToken token, Output? output = null)
    {
        if (output != null) Stage = "output";
        token.ThrowIfCancellationRequested();
        if (output != null) Images.Publish(output.Path, Renderer, output.Pixels, output.Overwrite, token);
        // Cancellation after the atomic rename cannot undo publication.
        current = candidate;
    }

    internal T Run<T>(Func<T> operation, Func<Failure, T> error, CancellationToken token)
    {
        Stage = "validate";
        try
        {
            token.ThrowIfCancellationRequested();
            return operation();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return Error(Check.Cancelled);
        }
        catch (ViewerException ex)
        {
            if (ex.Error.Code is "invalid_argument" or "frame_out_of_range") Stage = "validate";
            return Error(ex.Error);
        }
        catch (Exception ex)
        {
            string code = Stage switch
            {
                "open" or "backend" => "backend_unavailable", "load" => "invalid_model",
                "output" => "output_failed", "close" => "session_lost", _ => "render_failed"
            };
            return Error(new(code, ex.Message));
        }

        T Error(Failure failure) => error(failure with { Stage = failure.Stage ?? Stage });
    }

    public void Dispose()
    {
        if (Closed) return;
        Closed = true;
        Stage = "close";
        try { Renderer?.Dispose(); }
        finally { Scene?.Dispose(); }
    }
}

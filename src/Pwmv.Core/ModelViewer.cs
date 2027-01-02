using System.Collections.Frozen;
using Pwmv.Core.Commands;
using Pwmv.Core.Contracts;

namespace Pwmv.Core;

/// <summary>In-process model viewer. Operations on one instance are serialized and never start a worker.</summary>
public sealed class ModelViewer : IDisposable
{
    private readonly Lock sync = new();
    private ViewEngine? engine;
    private ViewerState state;

    private ModelViewer(ViewEngine engine, ViewerState initial)
    {
        this.engine = engine;
        state = initial;
    }

    /// <summary>Open a local model or a game: path with a profile. Dispose the successful value when finished.</summary>
    public static ViewerResult<ModelViewer> Open(string input, string? profile = null, string? gameDir = null,
        CancellationToken cancellationToken = default) =>
        Open(new(input, profile, gameDir), ViewerComposition.Create, cancellationToken);

    internal static ViewerResult<ModelViewer> Open(OpenRequest request, Func<ViewerServices> create, CancellationToken token)
    {
        var engine = new ViewEngine();
        var result = engine.Run<ViewerResult<ModelViewer>>(() =>
        {
            var candidate = engine.Open(request, create, token);
            var viewer = new ModelViewer(engine, Snapshot(candidate, engine.Scene.Info));
            engine.Commit(candidate, token);
            return new(viewer);
        }, failure => new(failure), token);
        if (!result.Succeeded) engine.Dispose();
        return result;
    }

    /// <summary>The last committed snapshot. Reading it does not render or change the revision.</summary>
    public ViewerState State { get { lock (sync) return state; } }

    /// <summary>Validate and evaluate a pose or camera change without writing an image.</summary>
    public ViewerResult<ViewerState> Set(ViewerPose? pose = null, ViewerCamera? camera = null,
        CancellationToken cancellationToken = default) => Apply(pose, camera, null, cancellationToken);

    /// <summary>Atomically replace a PNG file. Optional pose and camera changes commit only if publication succeeds.
    /// Rendering the current view alone preserves the revision.</summary>
    public ViewerResult<ViewerState> RenderPng(string path, int width = 1024, int height = 1024,
        ViewerPose? pose = null, ViewerCamera? camera = null, CancellationToken cancellationToken = default) =>
        Apply(pose, camera, (path, new(width, height)), cancellationToken);

    private ViewerResult<ViewerState> Apply(ViewerPose? pose, ViewerCamera? camera,
        (string Path, ImageSize Size)? image, CancellationToken token)
    {
        lock (sync)
        {
            if (engine == null) return new(new Failure("viewer_closed", "The viewer has been disposed."));
            var active = engine;
            return active.Run<ViewerResult<ViewerState>>(() =>
            {
                var candidate = active.Current;
                var next = state;
                if (pose != null || camera != null)
                {
                    var caps = active.Describe(candidate.View.Model);
                    var view = Settings.Merge(candidate.View, pose, camera, caps);
                    // Set skips rendering, so check the projection at the default output size before committing.
                    if (image == null && camera != null) Rendering.CameraTransform.Create(view.Camera, Images.Default);
                    candidate = active.Evaluate(view, token);
                    next = Snapshot(candidate, active.Scene.Info);
                }
                else if (image == null) throw Check.Invalid("set", "Specify a pose or camera.");

                ViewEngine.Output? output = image is { } png
                    ? new(Images.OutputPath(png.Path), active.Render(candidate, png.Size, token))
                    : null;
                active.Commit(candidate, token, output);
                state = next;
                return new(state);
            }, failure => new(failure), token);
        }
    }

    private static ViewerState Snapshot(ViewEngine.Snapshot candidate, ModelInfo info)
    {
        var model = candidate.View.Model;
        var camera = candidate.View.Camera;
        var warnings = candidate.Warnings().Collect(info);
        return new(candidate.Revision, info.Request.Input, info.Version, info.Engine, info.Backend, info.Baseline,
            new(model.Sequence, model.Frame, model.Skin, model.Lod, model.Bodygroups.ToFrozenDictionary()),
            new(camera.Target, camera.Distance, camera.Yaw, camera.Pitch, camera.Roll, camera.Fov),
            Array.AsReadOnly(Array.ConvertAll(warnings, w => new ViewerWarning(w.Code, w.Message, w.Count, w.Path))));
    }

    public void Dispose()
    {
        lock (sync)
        {
            var previous = engine;
            engine = null;
            previous?.Dispose();
        }
    }
}

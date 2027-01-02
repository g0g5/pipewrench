using System.Text.Json.Nodes;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Commands;

// Owned by one session thread. A Snapshot is replaced only after successful publication.
internal sealed class Viewer(string id) : IDisposable
{
    private sealed record Snapshot(long Revision, ViewState View, SceneFrame Frame);
    private Snapshot? current;
    private ViewState initial = null!;
    private IScene scene = null!;
    private IRenderer renderer = null!;

    internal long Revision => current?.Revision ?? 0;
    internal bool Closed { get; private set; }

    internal JsonObject Summary(DateTimeOffset? deadline)
    {
        var data = new JsonObject
        {
            ["session"] = id, ["revision"] = Revision, ["status"] = "ready", ["idleDeadline"] = deadline
        };
        Results.Identity(data, scene.Info);
        return data;
    }

    private Capabilities Describe(ModelState model) => new(scene.Describe(model), renderer.Limits, initial);

    internal Reply Execute(Command command, Func<ViewerServices> create, CancellationToken token)
    {
        string name = command.Name;
        string stage = "validate";
        try
        {
            token.ThrowIfCancellationRequested();
            if (command.IfRevision is long expected && expected != Revision)
                return Reply.Error(new("revision_conflict", $"Expected revision {expected}, current revision is {Revision}."),
                    name, id, Revision, expected);

            if (name == "close")
            {
                var response = Results.Header(name, id, Revision);
                response["closed"] = true;
                stage = "close";
                token.ThrowIfCancellationRequested();
                Dispose();
                return new(0, response);
            }

            var candidate = current;
            bool? clamped = null;
            if (name == "open")
            {
                stage = "open";
                var services = create();
                stage = "load";
                scene = services.Loader.Load(command.Model!, token);
                stage = "backend";
                renderer = services.CreateRenderer();
                Images.Validate(Images.Default, renderer.Limits.Image);
                stage = "evaluate";
                var frame = scene.Evaluate(scene.Initial, token);
                initial = new(scene.Initial, renderer.Fit(frame, Images.Default));
                candidate = new(1, initial, frame);
            }
            else if (name is "step" or "set" or "reset")
            {
                ViewState view = current!.View;
                var available = Describe(view.Model);
                if (name == "reset") view = initial;
                else if (name == "set") view = Settings.Merge(view, command.Changes!, available);
                else
                {
                    var model = view.Model;
                    double last = available.LastFrame(model);
                    double next = model.Frame!.Value + command.Step;
                    double actual = Math.Clamp(next, 0, last);
                    clamped = next != actual;
                    view = view with { Model = model with { Frame = actual } };
                }
                if (view.Model.Frame is double position)
                    Settings.Frame(position, Describe(view.Model).LastFrame(view.Model));
                stage = "evaluate";
                candidate = new(checked(Revision + 1), view, scene.Evaluate(view.Model, token));
            }

            var data = Results.Header(name, id, candidate!.Revision);
            Results.Identity(data, scene.Info);
            var caps = Describe(candidate.View.Model);
            switch (name)
            {
                case "capabilities":
                    caps.Describe(data, candidate.View.Model);
                    break;
                case "inspect":
                    stage = "inspect";
                    Results.Inspect(data, command, scene, candidate.Frame, caps, token);
                    break;
                case "open" or "set" or "step" or "reset" or "state" or "shot" or "sheet":
                    Results.State(data, scene.Info, candidate.View, caps);
                    if (clamped.HasValue) data["clamped"] = clamped;
                    if (name != "sheet")
                    {
                        var warnings = new WarningSummary();
                        warnings.Add(candidate.Frame);
                        data["warnings"] = warnings.ToJson(scene.Info);
                    }
                    if (name == "state") break;
                    stage = "render";
                    var size = command.Size ?? Images.Default;
                    if (name != "sheet") Images.Validate(size, renderer.Limits.Image);
                    var pixels = name == "sheet"
                        ? Images.Sheet(command, candidate.View, candidate.Frame, scene, caps, renderer, data, token)
                        : renderer.Render(new(candidate.Frame, candidate.View.Camera, candidate.View.Background, size), token);
                    stage = "output";
                    Images.Publish(id, command.Output, renderer, pixels, data, token);
                    current = candidate;
                    return new(0, data);
                default:
                    throw Check.Invalid("command");
            }
            token.ThrowIfCancellationRequested();
            return new(0, data);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return Error(Check.Cancelled);
        }
        catch (ViewerException ex)
        {
            if (ex.Error.Code is "invalid_argument" or "frame_out_of_range") stage = "validate";
            return Error(ex.Error);
        }
        catch (Exception ex)
        {
            string code = stage switch
            {
                "open" or "backend" => "backend_unavailable", "load" => "invalid_model",
                "output" => "output_failed", "close" => "session_lost", _ => "render_failed"
            };
            return Error(new(code, ex.Message));
        }

        Reply Error(Failure failure) => Reply.Error(failure with { Stage = failure.Stage ?? stage }, name,
            current == null ? null : id, current?.Revision);
    }

    public void Dispose()
    {
        if (Closed) return;
        Closed = true;
        try { renderer?.Dispose(); }
        finally { scene?.Dispose(); }
    }
}

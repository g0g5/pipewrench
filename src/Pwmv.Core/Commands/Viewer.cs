using System.Text.Json.Nodes;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Commands;

// The session thread owns the engine. Only session commands produce wire replies.
internal sealed class Viewer(string id) : IDisposable
{
    private readonly ViewEngine engine = new();
    internal long Revision => engine.Revision;
    internal bool Closed => engine.Closed;

    internal JsonObject Summary(DateTimeOffset? deadline)
    {
        var data = new JsonObject
        {
            ["session"] = id, ["revision"] = Revision, ["status"] = "ready", ["idleDeadline"] = deadline
        };
        Results.Identity(data, engine.Scene.Info);
        return data;
    }

    internal Reply Execute(Command command, Func<ViewerServices> create, CancellationToken token) =>
        engine.Run(() => ExecuteCore(command, create, token),
            failure => Reply.Error(failure, command.Name, Revision == 0 ? null : id, Revision == 0 ? null : Revision), token);

    private Reply ExecuteCore(Command command, Func<ViewerServices> create, CancellationToken token)
    {
        string name = command.Name;
        if (command.IfRevision is long expected && expected != Revision)
            return Reply.Error(new("revision_conflict", $"Expected revision {expected}, current revision is {Revision}."),
                name, id, Revision, expected);

        if (name == "close")
        {
            var response = Results.Header(name, id, Revision);
            response["closed"] = true;
            engine.Stage = "close";
            token.ThrowIfCancellationRequested();
            Dispose();
            return new(0, response);
        }

        var candidate = name == "open" ? engine.Open(command.Model!, create, token) : engine.Current;
        bool? clamped = null;
        if (name is "step" or "set" or "reset")
        {
            ViewState view = candidate.View;
            var available = engine.Describe(view.Model);
            if (name == "reset") view = engine.Initial;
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
            candidate = engine.Evaluate(view, token);
        }

        var scene = engine.Scene;
        var data = Results.Header(name, id, candidate.Revision);
        Results.Identity(data, scene.Info);
        var caps = engine.Describe(candidate.View.Model);
        switch (name)
        {
            case "capabilities":
                caps.Describe(data, candidate.View.Model);
                break;
            case "inspect":
                engine.Stage = "inspect";
                Results.Inspect(data, command, scene, candidate.Frame, caps, token);
                break;
            case "open" or "set" or "step" or "reset" or "state" or "shot" or "sheet":
                Results.State(data, scene.Info, candidate.View, caps);
                if (clamped.HasValue) data["clamped"] = clamped;
                if (name != "sheet") data["warnings"] = candidate.Warnings().ToJson(scene.Info);
                if (name == "state") break;
                engine.Stage = "render";
                var pixels = name == "sheet"
                    ? Images.Sheet(command, candidate.View, candidate.Frame, scene, caps, engine.Renderer, data, token)
                    : engine.Render(candidate, command.Size ?? Images.Default, token);
                engine.Stage = "output";
                string path = command.Output ?? Path.Combine(Path.GetTempPath(), "pwmv", id, $"{Guid.NewGuid():N}.png");
                data["image"] = new JsonObject
                {
                    ["path"] = path, ["width"] = pixels.Size.Width, ["height"] = pixels.Size.Height
                };
                engine.Commit(candidate, token, new(path, pixels, Overwrite: command.Output != null));
                return new(0, data);
            default:
                throw Check.Invalid("command");
        }
        token.ThrowIfCancellationRequested();
        return new(0, data);
    }

    public void Dispose() => engine.Dispose();
}

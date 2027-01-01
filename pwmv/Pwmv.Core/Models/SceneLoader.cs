using Pwmv.Core.Contracts;

namespace Pwmv.Core.Models;

internal sealed class SceneLoader(IResourceResolver resolver, IReadOnlyList<IModelAdapter> adapters) : ISceneLoader
{
    public IScene Load(OpenRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var resources = resolver.Open(request, token);
        try
        {
            var reader = new ModelReader();
            var document = reader.ReadRoot(request, resources, token);
            int version = document.Info.Version;
            IModelAdapter? selected = null;
            foreach (var adapter in adapters)
            {
                if (!adapter.Supports(version)) continue;
                if (selected != null)
                    throw new ViewerException(new("backend_unavailable", $"Multiple adapters for MDL {version}.", Stage: "open"));
                selected = adapter;
            }
            if (selected == null)
                throw new ViewerException(new("unsupported_mdl_version", $"No adapter for MDL {version}.", Stage: "open"));
            token.ThrowIfCancellationRequested();
            return selected.Create(document, resources, reader, token);
        }
        catch
        {
            resources.Dispose();
            throw;
        }
    }

    internal static void ValidateContext(OpenRequest request, IResourceSet resources, string engine, CancellationToken token)
    {
        var context = resources.Context;
        bool game = request.Input.StartsWith("game:", StringComparison.OrdinalIgnoreCase);
        if ((game || engine == "source") && string.IsNullOrWhiteSpace(context.Profile))
            throw new ViewerException(new("profile_required", "This model requires a game profile.", 2, "profile", Stage: "open"));
        if (context.Profile != null)
        {
            if (!string.Equals(context.Engine, engine, StringComparison.OrdinalIgnoreCase))
                throw new ViewerException(new("profile_mismatch", $"Expected a {engine} profile.", 2, "profile", Stage: "open"));
            if (string.IsNullOrWhiteSpace(context.GameDir) || string.IsNullOrWhiteSpace(context.InstallDir))
                throw new ViewerException(new("game_dir_required", "Cannot determine the game content directory.", 2, "gameDir", Stage: "open"));
        }
        if (game || engine != "source") return;

        var root = resources.Root;
        var local = Path.GetFullPath(request.Input);
        const StringComparison comparison = StringComparison.OrdinalIgnoreCase;
        string path = root.VirtualPath.Replace('\\', '/');
        if (context.LocalRoot == null || root.Origin.Entry != null ||
            !local.Equals(Path.GetFullPath(root.Origin.Path), comparison) ||
            !path.StartsWith("models/", comparison) || path.Split('/').Any(s => s is "" or "." or "..") ||
            local.Split('\\', '/').Count(s => s.Equals("models", comparison)) != 1 ||
            !local.Equals(Path.GetFullPath(Path.Combine(context.LocalRoot, path)), comparison))
            throw new ViewerException(new("invalid_model_path",
                "Place the Source model under a single <content root>/models/ directory.", 2, "input", Path: local, Stage: "open"));

        var hit = resources.Find(root.VirtualPath, token);
        if (hit == null || hit.Origin.Entry != null || !local.Equals(Path.GetFullPath(hit.Origin.Path), comparison))
            throw new ViewerException(new("invalid_model_path",
                $"The mounted entry for {path} does not match the selected local model.", 2, "input", Path: local, Stage: "open"));
    }
}

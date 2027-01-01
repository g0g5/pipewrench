using Pipewrench.Tools;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Resources;

internal sealed class ResourceResolver : IResourceResolver
{
    private readonly Store? store;
    private readonly IReadOnlyDictionary<int, string>? steamApps;
    private readonly GoldSrcOptions? gold;
    private readonly long maxDecodedBytes = ResourceIndex.MaxBufferBytes;

    public ResourceResolver() { }

    internal ResourceResolver(Store store, IReadOnlyDictionary<int, string> steamApps, bool addons, bool hd,
        bool downloads, string? language, long maxDecodedBytes)
    {
        this.store = store;
        this.steamApps = steamApps;
        gold = new(addons, hd, downloads, language);
        this.maxDecodedBytes = maxDecodedBytes;
    }

    public IResourceSet Open(OpenRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        bool fromGame = request.Input.StartsWith("game:", StringComparison.OrdinalIgnoreCase);
        if (fromGame && request.Profile == null)
            throw new ViewerException(new("profile_required", "A game path requires a profile.", 2, "profile"));

        var index = new ResourceIndex(maxDecodedBytes);
        string? localRoot = null;
        Resource? local = null;
        if (!fromGame)
        {
            string file;
            try { file = Path.GetFullPath(request.Input); }
            catch (Exception ex) when (ResourceIndex.IsFileError(ex))
            {
                throw new ViewerException(new("invalid_model_path", ex.Message, 2, "input", Path: request.Input));
            }
            if (!File.Exists(file)) throw Missing(file);
            string folder = Path.GetDirectoryName(file)!;
            localRoot = ContentRoot(folder);
            index.AddDirectory(localRoot ?? folder);
            string name = localRoot == null ? Path.GetFileName(file) : Path.GetRelativePath(localRoot, file);
            local = index.Loose(name.Replace('\\', '/'), file);
        }

        GameContext context = new(null, null, null, null, null, localRoot);
        if (request.Profile != null)
        {
            var profile = LoadProfile(request.Profile);
            var template = Game.All.FirstOrDefault(g => g.Id == profile.Template);
            string install = Path.GetFullPath(profile.Directory());
            string? gameDir = request.GameDir ?? (template == null ? null : Path.Combine(install, template.Mod));
            if (gameDir == null || !Directory.Exists(gameDir))
                throw new ViewerException(new("game_dir_required", "Specify an existing content directory with --game-dir.",
                    2, "gameDir", Path: gameDir));

            gameDir = Path.TrimEndingDirectorySeparator(Path.GetFullPath(gameDir));
            context = new(profile.Id, profile.Template, profile.Engine(), install, gameDir, localRoot);
            if (context.Engine == "source")
                new SourceMounts(index, install, gameDir, steamApps).Load(token);
            else
                (gold ?? GoldSrcOptions.Detect(profile, template)).Mount(index, gameDir, install, token);
        }

        token.ThrowIfCancellationRequested();
        var root = local ?? index.Find(request.Input[5..], token) ?? throw Missing(request.Input);
        return new ResourceSet(context, root, index);
    }

    private Profile LoadProfile(string id)
    {
        try
        {
            if ((store ?? Store.Load()).Profiles.TryGetValue(id, out var profile)) return profile;
            throw new ViewerException(new("profile_not_found", $"Unknown profile '{id}'.", 2, "profile"));
        }
        catch (Exception ex) when (ResourceIndex.IsFileError(ex) || ex is Tomlyn.TomlException)
        {
            throw new ViewerException(new("invalid_profile", ex.Message, 2, "profile", Path: Store.FileName));
        }
    }

    private static ViewerException Missing(string path) =>
        new(new("model_not_found", $"Model not found: {path}", Path: path, Stage: "open"));

    // Only the model reader knows whether a unique models/ path is required.
    private static string? ContentRoot(string folder)
    {
        string? result = null;
        for (var dir = new DirectoryInfo(folder); dir != null; dir = dir.Parent)
        {
            if (!dir.Name.Equals("models", StringComparison.OrdinalIgnoreCase)) continue;
            if (result != null) return null;
            result = dir.Parent?.FullName;
        }
        return result;
    }

    private sealed class ResourceSet(GameContext context, Resource root, ResourceIndex index) : IResourceSet
    {
        public GameContext Context => context;
        public Resource Root => root;
        public IReadOnlyList<Warning> Warnings => index.Warnings;
        public Resource? Find(string virtualPath, CancellationToken token) => index.Find(virtualPath, token);
        public void Dispose() => index.Clear();
    }
}

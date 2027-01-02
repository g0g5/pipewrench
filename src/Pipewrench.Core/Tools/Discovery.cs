using Microsoft.Win32;
using ValveKeyValue;

namespace Pipewrench.Tools;

internal static class Discovery
{
    private static readonly string[] Shared = ["hammer", "hammerplusplus", "hlmv", "studiomdl"];
    private static readonly string[] Source = [.. Shared, "vpk", "gmad", "vbsp", "vvis", "vrad", "vtex", "hlfaceposer", "vmtedit", "bspzip"];
    private static readonly string[] GoldSrc = [.. Shared, "hlcsg", "hlbsp", "hlvis", "hlrad", "qcsg", "qbsp2", "vis", "rad"];

    public static string DefaultMode(string path) => Path.GetFileNameWithoutExtension(path).ToLowerInvariant() switch
    {
        "hammer" or "hammerplusplus" or "hlmv" or "hlfaceposer" or "vmtedit" or "crowbar" => "detach",
        _ => "wait"
    };

    private static Tool Builtin(string path, string? mod = null)
    {
        string id = Path.GetFileNameWithoutExtension(path);
        string name = id switch
        {
            "hammer" => "Hammer Editor",
            "hammerplusplus" => "Hammer++",
            "hlmv" => "Half-Life Model Viewer",
            "studiomdl" => "StudioMDL",
            _ => id
        };
        return new()
        {
            Name = name, Path = path, Mode = DefaultMode(path),
            Args = mod == null ? null : ["-game", mod],
            Env = mod == null ? null : new() { ["VPROJECT"] = mod }
        };
    }

    public static Settings Probe(string name, string engine, string dir)
    {
        var settings = new Settings { Name = name, Engine = engine, InstallDir = dir };
        foreach (var id in engine == "source" ? Source : GoldSrc)
        {
            var path = Path.Combine("bin", id + ".exe");
            if (File.Exists(Path.Combine(dir, path))) settings.Builtins[id] = Builtin(path);
        }
        return settings;
    }

    private static Settings FromGame(Game game, string directory, Dictionary<string, string> libraries)
    {
        // Crowbar references tools shipped in other Steam apps as siblings under common.
        // Resolve these to the actual library when Steam has placed them on another drive.
        string Locate(string path)
        {
            var parts = path.Split('\\', 3);
            return parts is ["..", var folder, var file] && libraries.TryGetValue(folder, out var root)
                ? Path.GetRelativePath(directory, Path.Combine(root, file)) : path;
        }

        string mod = Path.Combine("${installDir}", game.Mod);
        string? project = game.GoldSrc ? null : mod;
        var settings = new Settings
        {
            Name = game.Name, Engine = game.GoldSrc ? "goldsrc" : "source", InstallDir = directory
        };
        var tools = settings.Builtins;
        tools.Add("game", new Tool
        {
            Name = game.Name, Path = Locate(game.Exe), Mode = "detach",
            Args = ["-game", game.GoldSrc ? Path.GetFileName(game.Mod) : mod]
        });
        var bin = game.GoldSrc && game.Bin == "bin" ? @"..\Half-Life SDK\Model Tools" : game.Bin;
        Add(Path.Combine(bin, "studiomdl.exe"), project);
        Add(game.Viewer ?? (game.GoldSrc ? Game.JedViewer : Path.Combine(bin, "hlmv.exe")), project);
        Add(game.Editor ?? (game.GoldSrc ? @"..\Half-Life SDK\Hammer Editor\hammer.exe" : Path.Combine(bin, "hammer.exe")), project);
        Add(game.Packer ?? (game.GoldSrc ? @"..\Left 4 Dead 2\bin\vpk.exe" : Path.Combine(bin, "vpk.exe")), null);
        return settings;

        void Add(string path, string? gameDir) =>
            tools.Add(Path.GetFileNameWithoutExtension(path), Builtin(Locate(path), gameDir));
    }

    public static Dictionary<string, Settings> Steam(Action<string>? diagnostic = null, CancellationToken token = default)
    {
        var directories = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var installed = DiscoverApps(diagnostic, directories, forTemplates: true, token);
        return Game.All.Where(game => installed.ContainsKey(game.AppId))
            .ToDictionary(game => game.Id, game => FromGame(game, installed[game.AppId], directories));
    }

    internal static Dictionary<int, string> SteamApps(Action<string>? diagnostic = null,
        Dictionary<string, string>? directories = null) => DiscoverApps(diagnostic, directories, forTemplates: false);

    private static Dictionary<int, string> DiscoverApps(Action<string>? diagnostic,
        Dictionary<string, string>? directories, bool forTemplates, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var steam = Environment.GetEnvironmentVariable("SteamPath");
        if (steam == null && OperatingSystem.IsWindows())
            steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string
                ?? Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) as string;
        if (string.IsNullOrEmpty(steam)) return [];

        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { steam };
        var folders = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
        if (File.Exists(folders) && Read(folders, diagnostic) is { } entries)
        {
            foreach (var (index, entry) in entries)
            {
                if (!int.TryParse(index, out _)) continue;
                var dir = entry.TryGetValue("path", out var path) ? path.ToString() : entry.ToString();
                if (Path.IsPathFullyQualified(dir)) roots.Add(dir);
            }
        }

        var installed = new Dictionary<int, string>();
        foreach (var root in roots)
        {
            var apps = Path.Combine(root, "steamapps");
            if (!Directory.Exists(apps)) continue;
            foreach (var file in Directory.EnumerateFiles(apps, "appmanifest_*.acf"))
            {
                token.ThrowIfCancellationRequested();
                if (Read(file, diagnostic) is not { } entry ||
                    !entry.TryGetValue("appid", out var app) || !int.TryParse(app.ToString(), out int id) ||
                    !entry.TryGetValue("installdir", out var folder)) continue;
                if (entry.TryGetValue("StateFlags", out var flags) &&
                    int.TryParse(flags.ToString(), out var state) && (state & 4) == 0) continue;
                var name = folder.ToString();
                if (name is "" or "." or ".." || name != Path.GetFileName(name)) continue;
                var dir = Path.GetFullPath(Path.Combine(apps, "common", name));
                if (!Directory.Exists(dir)) continue;
                // App 730 now distributes CS2; only select its legacy Source installation.
                if (forTemplates && id == 730 && (File.Exists(Path.Combine(dir, "csgo.exe")) ||
                    entry.TryGetValue("name", out var title) && title.ToString() == "Counter-Strike: Global Offensive"))
                    id = 4465480;
                installed.TryAdd(id, dir);
                directories?.TryAdd(name, dir);
            }
        }
        return installed;
    }

    private static KVObject? Read(string file, Action<string>? diagnostic)
    {
        try
        {
            using var stream = File.OpenRead(file);
            return KVSerializer.Create(KVSerializationFormat.KeyValues1Text)
                .Deserialize(stream, new KVSerializerOptions { HasEscapeSequences = true }).Root;
        }
        catch (Exception ex) when (ex is KeyValueException or IOException or UnauthorizedAccessException)
        {
            diagnostic?.Invoke($"{file}: {ex.Message}");
            return null;
        }
    }
}

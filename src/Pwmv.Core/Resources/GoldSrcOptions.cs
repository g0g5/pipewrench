using System.Text.RegularExpressions;
using Microsoft.Win32;
using Pipewrench.Tools;
using ValveKeyValue;

namespace Pwmv.Core.Resources;

internal sealed record GoldSrcOptions(bool Addons, bool Hd, bool Downloads, string? Language)
{
    public static GoldSrcOptions Detect(Profile profile, Game? template)
    {
        string[] args = profile.Snapshot.Builtins.ContainsKey("game") || profile.CustomTools.ContainsKey("game")
            ? profile.Effective("game").Args ?? [] : [];
        bool Flag(string flag) => args.Contains(flag, StringComparer.OrdinalIgnoreCase);
        bool addons = Flag("-addons") || Enabled("addons_folder");
        bool hd = !Flag("-nohdmodels") && Enabled("hdmodels");
        int languageIndex = Array.FindIndex(args, a => a.Equals("-language", StringComparison.OrdinalIgnoreCase));
        string? language = languageIndex >= 0 && languageIndex + 1 < args.Length ? args[languageIndex + 1]
            : SteamLanguage(profile.Directory(), template?.AppId);
        return new(addons, hd, true, language);
    }

    private static bool Enabled(string name)
    {
        if (!OperatingSystem.IsWindows()) return false;
        try
        {
            return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Half-Life\Settings", name, null) is 1 or "1";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return false;
        }
    }

    private static string? SteamLanguage(string install, int? id)
    {
        if (id != null && new DirectoryInfo(install).Parent?.Parent is { } apps)
        {
            string manifest = Path.Combine(apps.FullName, $"appmanifest_{id}.acf");
            try
            {
                if (File.Exists(manifest))
                {
                    using var file = File.OpenRead(manifest);
                    var info = KVSerializer.Create(KVSerializationFormat.KeyValues1Text).Deserialize(file).Root;
                    if (info.TryGetValue("UserConfig", out var config) && config.TryGetValue("language", out var value))
                        return value.ToString();
                }
            }
            catch (Exception ex) when (ResourceIndex.IsFileError(ex) || ex is KeyValueException) { }
        }
        return Environment.GetEnvironmentVariable("SteamAppLanguage");
    }

    public void Mount(ResourceIndex index, string gameDir, string install, CancellationToken token)
    {
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string valve = Path.GetFullPath("valve", install);
        string? current = gameDir;
        while (current != null && !current.Equals(valve, StringComparison.OrdinalIgnoreCase))
        {
            token.ThrowIfCancellationRequested();
            if (!visited.Add(current))
            {
                index.Missing(current, "Cyclic fallback_dir.");
                break;
            }
            Add(current);
            string file = Path.Combine(current, "liblist.gam");
            current = null;
            if (!File.Exists(file)) break;
            try
            {
                foreach (string line in File.ReadLines(file))
                {
                    token.ThrowIfCancellationRequested();
                    var match = Fallback.Match(line);
                    if (!match.Success) continue;
                    string mod = match.Groups["mod"].Value;
                    if (mod is "" or "." or ".." || mod != Path.GetFileName(mod) || mod.Contains(':'))
                        index.Missing(file, $"Invalid fallback_dir '{mod}'.");
                    else
                        current = Path.GetFullPath(mod, install);
                    break;
                }
            }
            catch (Exception ex) when (ResourceIndex.IsFileError(ex)) { index.Missing(file, ex.Message); }
        }
        Add(valve);

        void Add(string path)
        {
            // HL25 probes rank addon before language and base. The HD position is provisional.
            if (Addons) Optional(path + "_addon");
            if (Language is { Length: > 0 } && !Language.Equals("english", StringComparison.OrdinalIgnoreCase) &&
                Language.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')) Optional(path + "_" + Language);
            if (Hd) Optional(path + "_hd");
            if (Directory.Exists(path)) index.AddDirectory(path);
            else index.Missing(path, "Content directory not found.");
            if (Downloads && path.Equals(gameDir, StringComparison.OrdinalIgnoreCase)) Optional(path + "_downloads");
        }

        void Optional(string path)
        {
            if (Directory.Exists(path)) index.AddDirectory(path);
        }
    }

    private static readonly Regex Fallback = new("""^\s*"?fallback_dir"?\s+(?:"(?<mod>[^"]*)"|(?<mod>[^\s/]+))""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}

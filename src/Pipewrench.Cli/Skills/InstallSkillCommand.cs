namespace Pipewrench.Skills;

internal static class InstallSkillCommand
{
    public static int Run(string[] args)
    {
        bool global = false;
        string? agent = null;
        for (int i = 1; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--global" when !global:
                    global = true;
                    break;
                case "--agent" when agent == null:
                    if (++i == args.Length || !ValidName(args[i]))
                    {
                        Console.Error.WriteLine("Specify --agent <name> without a leading dot or path, e.g. --agent codex.");
                        return 2;
                    }
                    agent = args[i];
                    break;
                default:
                    Console.Error.WriteLine($"Unexpected or repeated argument: {args[i]}");
                    return 2;
            }
        }

        try
        {
            string root = global
                ? Environment.GetEnvironmentVariable("USERPROFILE") ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
                : Environment.CurrentDirectory;
            string directory = Path.GetFullPath(Path.Combine("." + (agent ?? "agents"), "skills", "pipewrench"), root);
            string target = Path.Combine(directory, "SKILL.md");
            using var skill = typeof(InstallSkillCommand).Assembly.GetManifestResourceStream("pipewrench.SKILL.md")
                ?? throw new IOException("Embedded Pipewrench skill not found.");
            Directory.CreateDirectory(directory);
            string temp = Path.Combine(directory, Path.GetRandomFileName());
            try
            {
                using (var file = File.Create(temp)) skill.CopyTo(file);
                File.Move(temp, target, overwrite: true);
            }
            finally { File.Delete(temp); }
            Console.WriteLine($"Installed Pipewrench skill: {target}");
            return 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    private static bool ValidName(string name) =>
        name.Length > 0 && name[0] is not ('.' or '-') && name[^1] != '.' &&
        !name.Any(char.IsWhiteSpace) && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
}

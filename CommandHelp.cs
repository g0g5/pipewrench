namespace Pipewrench;

internal static class CommandHelp
{
    private const string Overview = """
        Pipewrench · Source and GoldSrc tools

          pipewrench profile [list|scan|create|edit|show|refresh|delete] [id]
          pipewrench tool <list|show|add|edit|remove|reset> [id] -p <profile>
          pipewrench run [tool] [-p <profile>] [--wait|--detach] [-- <args>...]
          pipewrench upack -i <file|directory> -o <directory> [--include <path>]... [--dry-run] [--json]
          pipewrench upack -i <file|directory> --list [--json]
          pipewrench decompile -i <file|directory> -o <directory> [--dry-run] [--json]
          pipewrench install-skill [--global] [--agent <name>]

        For details, run pipewrench <command> --help or pipewrench help <command>.
        Use -h as a shortcut for --help.
        """;

    public static bool TryShow(string[] args, out int exitCode)
    {
        exitCode = 0;
        if (args is ["help", ..])
            args = args[1..];
        else if (args.Length > 0 && !HasHelpFlag(args))
            return false;

        switch (args.FirstOrDefault())
        {
            case null or "-h" or "--help":
                Console.WriteLine(Overview);
                break;
            case "profile" or "tool":
                string? action = args.Length > 1 && !args[1].StartsWith('-') ? args[1] : null;
                exitCode = ShowManagement(args[0], action);
                break;
            case "upack":
                ShowAsset("upack", "Unpack game archives.", "archive", "pak01_dir.vpk", "assets");
                break;
            case "decompile":
                ShowAsset("decompile", "Decompile MDL models.", "MDL file", "model.mdl", "source");
                break;
            case "run":
                Console.WriteLine(Run);
                break;
            case "install-skill":
                Console.WriteLine(InstallSkill);
                break;
            default:
                exitCode = UnknownCommand(args[0]);
                break;
        }
        return true;
    }

    private static bool HasHelpFlag(string[] args)
    {
        foreach (string arg in args)
        {
            if (arg == "--" && args[0] == "run") break;
            if (arg is "-h" or "--help") return true;
        }
        return false;
    }

    public static int UnknownCommand(string command)
    {
        Console.Error.WriteLine($"Unknown command: {command}");
        Console.Error.WriteLine(Overview);
        return 2;
    }

    private static void ShowAsset(string command, string summary, string input, string example, string output)
    {
        Console.WriteLine($"""
            {summary}

            Usage:
              pipewrench {command} -i <file|directory> -o <directory> [options]

            {(command == "upack" ? "Required for extraction" : "Required arguments")}:
              -i, --input <file|directory>  Input {input} or directory (recursive)
              -o, --output <directory>      Separate output directory

            Options:
                  --dry-run                 Preview outputs without writing files
                  --json                    Print the report as JSON
              -h, --help                    Show this help and exit

            Existing files at matching output paths are overwritten.

            Examples:
              pipewrench {command} -i {example} -o {output}
              pipewrench {command} -i input -o {output} --dry-run
            """);
        if (command == "upack")
            Console.WriteLine("""

                Select archive entries:
                  pipewrench upack -i pak01_dir.vpk -o assets --include models/one.mdl --include materials/

                      --include <path>          Match an exact file or end a directory path with / or \
                                                Repeat to select more paths. Matching ignores case.
                      --include=<path>          Use for names that match options, e.g. --include=--json

                Browse archive indexes:
                  pipewrench upack -i <file|directory> --list [--json]

                      --list                    Show the archive tree from its index
                                                Cannot be combined with -o, --dry-run or --include
                """);
    }

    private const string Run = """
        Launch a tool using a game profile.

        Usage:
          pipewrench run [tool] [-p <profile>] [--wait|--detach]
                         [--no-default-args] [--dry-run [--json]] [-- <args>...]

        In scripts, specify the tool ID and, if multiple profiles match, the profile ID.

        Options:
          -p, --profile <profile>  Use the specified game profile
              --wait               Wait for the tool and return its exit code
              --detach             Return as soon as the tool starts
              --no-default-args    Skip the tool's configured arguments
              --dry-run            Preview the launch without starting the tool
              --json               Print the launch as JSON (requires --dry-run)
              -- <args>...         Pass all remaining arguments directly to the tool
          -h, --help               Show this help and exit

        Examples:
          pipewrench run hammer -p tf2 --dry-run
          pipewrench run studiomdl -p tf2 -- example.qc
        """;

    private const string InstallSkill = """
        Install or replace the bundled SKILL.md in .agents/skills/pipewrench.

        Usage:
          pipewrench install-skill [--global] [--agent <name>]

        Options:
              --global        Install in your home directory instead of the current one
              --agent <name>  Use .<name> instead of .agents (omit the leading dot)
          -h, --help          Show this help and exit

        Example:
          pipewrench install-skill --global --agent codex
        """;

    private sealed record Operation(string Name, string Arguments, string Summary,
        string? Options = null, string? Note = null);

    private static readonly Operation[] Profiles =
    [
        new("list", "", "List saved game profiles."),
        new("scan", "[--all | <id>...]", "Find Steam games and create or refresh selected profiles.",
            """
                  --all                Select all detected games instead of supplying IDs
                  --dry-run            Preview changes without saving profiles
            """, "In scripts, specify --all, one or more IDs, or --dry-run."),
        new("create", "[id]", "Create a game profile interactively or from JSON.",
            """
                  --replace            Replace an existing profile with the same ID
                  --from-json          Read JSON from stdin (required in scripts)
            """),
        new("edit", "<id>", "Edit a profile interactively or from JSON.",
            "      --from-json          Read changes from stdin (required in scripts)"),
        new("show", "<id>", "Show the complete profile, including tools and overrides."),
        new("refresh", "<id>", "Detect installed tools again and keep user overrides.",
            "      --dry-run            Preview changes without saving the profile"),
        new("delete", "<id>", "Delete the saved profile without deleting game files.")
    ];

    private static readonly Operation[] Tools =
    [
        new("list", "", "List tools and their availability."),
        new("show", "<id>", "Show the tool's launch settings and overrides."),
        new("add", "[id]", "Add a custom tool.",
            """
                  --path <file>        Absolute path or path relative to the game directory
                  --from-json          Read the tool definition from standard input
            """, "In scripts, provide an ID and --path or use --from-json."),
        new("edit", "<id>", "Edit a custom tool or override a built-in tool.",
            "      --from-json          Read changes from stdin (required in scripts)"),
        new("remove", "<id>", "Remove a custom tool without deleting its executable."),
        new("reset", "<id>", "Clear overrides for a built-in tool.")
    ];

    private static int ShowManagement(string command, string? action)
    {
        bool tool = command == "tool";
        var operations = tool ? Tools : Profiles;
        string profile = tool ? " -p <profile>" : "";
        string? note;
        if (action == null)
        {
            Console.WriteLine(tool ? "Manage tools in a game profile." : "Manage game profiles.");
            Console.WriteLine($"""

                Usage:
                  pipewrench {command} [action] [id]{profile} [options]

                Actions (default: list):
                """);
            foreach (var item in operations)
                Console.WriteLine($"  {item.Name,-10} {item.Summary}");
            Console.WriteLine("\nCommon options:");
            note = $"Run pipewrench {command} <action> --help for action-specific options.";
        }
        else
        {
            var item = operations.FirstOrDefault(op => op.Name == action);
            if (item == null)
            {
                Console.Error.WriteLine($"Unknown command: {command} {action}");
                return 1;
            }
            string arguments = item.Arguments.Length == 0 ? "" : " " + item.Arguments;
            Console.WriteLine($"""
                {item.Summary}

                Usage:
                  pipewrench {command} {action}{arguments}{profile} [options]

                Options:
                """);
            if (item.Options != null) Console.WriteLine(item.Options);
            note = item.Note;
        }
        if (tool) Console.WriteLine("  -p, --profile <profile>  Select a game profile (required in scripts)");
        Console.WriteLine("      --json               Print the result as JSON");
        Console.WriteLine("  -h, --help               Show this help and exit");
        if (note != null) Console.WriteLine($"\n{note}");
        return 0;
    }
}

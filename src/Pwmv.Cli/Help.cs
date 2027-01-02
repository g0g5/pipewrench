using Pwmv.Core.Commands;

namespace Pwmv.Cli;

internal static class Help
{
    private static readonly Dictionary<string, (string Usage, string Details)> Commands = new()
    {
        ["open"] = ("-i <model> [-p <profile>] [--game-dir <directory>] [--idle-timeout <seconds>] [-o <png>]",
            """
            Supported MDLs are GoldSrc v10 and Source v44–49.
            Source v49 is a preview and reports unverified_format.

              -i, --input <model>           Local MDL or game:models/... virtual path
              -p, --profile <id>            Required for Source and game: inputs
                  --game-dir <directory>    Override the profile content directory
                  --idle-timeout <seconds>  Close after inactivity (default 900, 0 to disable)
            """),
        ["list"] = ("", "List live sessions without extending their idle deadlines."),
        ["state"] = ("-s <id>", "Show environment, revision, warnings and replayable settings."),
        ["capabilities"] = ("-s <id>", "Show supported commands, sections, settings and image limits."),
        ["inspect"] = ("<section> -s <id> [--filter <text>]",
            "Use capabilities to find sections. --filter matches a name substring, ignoring case."),
        ["set"] = ("-s <id> <options... | --from-json> [-o <png>]",
            """
            Change the current view and publish a preview. Use capabilities for available values.
              --view <iso|front|left|back|right|top|bottom>  Reset all three angles
              --yaw <n> --pitch <n> --roll <n>              Degrees, incompatible with --view
              --target <x,y,z> --distance <n>               Model units
              --fov <degrees> --projection <type>           Horizontal field of view
              --sequence <id> --frame <n>                   Exact name or index, fractional frame
              --skin <id> --bodygroup <id>=<value> --lod <id>
              --mode <name> --overlay <list|none> --background <#RRGGBB>
              --controller, --blend, --pose, --flex <id>=<value> (when supported)
              --ground <on|off> --shadow <on|off> (when supported)
              --from-json  Read one settings object from stdin instead of state options

            Example
              pwmv set -s <id> --view front --overlay 'bones,attachments'
            """),
        ["step"] = ("-s <id> [--frames <integer>] [-o <png>]",
            "Advance by --frames (default 1). Negative values move backwards. Stops at either endpoint."),
        ["reset"] = ("-s <id> [-o <png>]", "Restore the initial settings and publish a preview."),
        ["shot"] = ("-s <id> [--size <WxH>] [-o <png>]", "Render the current state at --size (default 1024x1024)."),
        ["sheet"] = ("-s <id> (--views <list> | --frames <list> | --skins <list>) [--columns <n>] [--size <WxH>] [-o <png>]",
            "Choose one comma-separated list. Cells default to 512x512 in row order, with ceil(sqrt(count)) columns."),
        ["close"] = ("-s <id>", "Release resources and remove the session. Published images remain available.")
    };

    internal static bool Known(string name) => Commands.ContainsKey(name);

    internal static bool Show(string[] args)
    {
        if (args.Length != 0 && args[0] != "help" && !args.Any(a => a is "--help" or "-h")) return false;
        string? name = args.ElementAtOrDefault(args.FirstOrDefault() == "help" ? 1 : 0);
        if (name is null or "--help" or "-h")
        {
            Console.WriteLine("pwmv · Source and GoldSrc model viewer\n");
            foreach (var (command, info) in Commands) Console.WriteLine($"  pwmv {command} {info.Usage}".TrimEnd());
            Console.WriteLine("\nRun pwmv <command> --help or pwmv help <command> for details. Use -h for --help.");
            return true;
        }

        if (!Commands.TryGetValue(name, out var item)) throw Check.Invalid("command", $"Unknown command: {name}");
        Console.WriteLine($"Usage\n  pwmv {name} {item.Usage}\n\n{item.Details}\n");
        if (name is not ("open" or "list"))
            Console.WriteLine("  -s, --session <id>       Required session ID\n      --if-revision <n>    Require this revision when execution starts");
        if (name is "open" or "set" or "step" or "reset" or "shot" or "sheet")
            Console.WriteLine("  -o, --output <png>       Replace a PNG or omit to generate a unique temporary path");
        Console.WriteLine("      --json               Print one JSON result\n  -h, --help               Show this help and exit");
        return true;
    }
}

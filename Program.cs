using Pipewrench.Assets;
using Pipewrench.Skills;
using Pipewrench.Tools;

switch (args.FirstOrDefault())
{
    case "profile" or "tool" or "run":
        return ToolCommand.Run(args);
    case "upack":
        return AssetCommand.Run(args, new PackageHandler());
    case "decompile":
        return AssetCommand.Run(args, new ModelHandler());
    case "install-skill":
        return InstallSkillCommand.Run(args);
    default:
        var output = args.Length == 0 ? Console.Out : Console.Error;
        if (args.Length != 0) output.WriteLine($"Unknown command: {args[0]}");
        output.WriteLine("""
            Pipewrench · Source and GoldSrc tools

              pipewrench profile [list|scan|create|edit|show|refresh|delete] [id]
              pipewrench tool <list|show|add|edit|remove|reset> [id] -p <profile>
              pipewrench run [tool] [-p <profile>] [--wait|--detach] [-- <args>...]
              pipewrench upack -i <file|directory> -o <directory> [--dry-run] [--json]
              pipewrench decompile -i <file|directory> -o <directory> [--dry-run] [--json]
              pipewrench install-skill [--global] [--agent <name>]
            """);
        return args.Length == 0 ? 0 : 2;
}

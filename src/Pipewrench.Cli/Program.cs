using Pipewrench;
using Pipewrench.Assets;
using Pipewrench.Skills;
using Pipewrench.Tools;

if (CommandHelp.TryShow(args, out int exitCode))
    return exitCode;

switch (args[0])
{
    case "profile" or "tool" or "run":
        return ToolCommand.Run(args);
    case "upack" or "decompile":
        return AssetCommand.Run(args);
    case "install-skill":
        return InstallSkillCommand.Run(args);
    default:
        return CommandHelp.UnknownCommand(args[0]);
}

namespace Pipewrench.Tests;

public sealed class HelpTests
{
    private static string Help(PipewrenchCli cli, params string[] args)
    {
        var result = cli.Run(args);
        Assert.Equal(0, result.ExitCode);
        Assert.Empty(result.Stderr);
        return result.Stdout;
    }

    [Fact]
    public void TopLevelHelpMatchesTheOverview()
    {
        using var cli = new PipewrenchCli();
        string overview = Help(cli);
        Assert.Contains("Pipewrench · Source and GoldSrc tools", overview);
        Assert.Contains("pipewrench upack", overview);
        Assert.Equal(overview, Help(cli, "-h"));
        Assert.Equal(overview, Help(cli, "--help"));
        Assert.Equal(overview, Help(cli, "help"));
    }

    [Theory]
    [InlineData("profile", "scan", "create", "refresh", "--json")]
    [InlineData("tool", "add", "remove", "reset", "-p, --profile", "--json")]
    [InlineData("run", "--wait", "--detach", "--no-default-args", "--dry-run", "--json", "-- <args>")]
    [InlineData("upack", "-i, --input", "-o, --output", "--dry-run", "--json", "archive")]
    [InlineData("decompile", "-i, --input", "-o, --output", "--dry-run", "--json", "MDL")]
    [InlineData("install-skill", "--global", "--agent <name>")]
    public void CommandHelpListsOptionsWithoutRunning(string command, params string[] expected)
    {
        using var cli = new PipewrenchCli();
        string help = Help(cli, command, "-h");
        Assert.Contains($"pipewrench {command} ", help);
        Assert.Contains("-h, --help", help);
        foreach (string text in expected) Assert.Contains(text, help);
        Assert.Equal(command == "upack", help.Contains("--list"));
        Assert.Equal(command == "upack", help.Contains("--include"));
        Assert.Equal(help, Help(cli, command, "--help"));
        Assert.Equal(help, Help(cli, "help", command));
        Assert.Empty(Directory.GetFileSystemEntries(cli.Root));
    }

    [Theory]
    [InlineData("profile", "list")]
    [InlineData("profile", "scan", "--all", "--dry-run", "<id>...")]
    [InlineData("profile", "create", "[id]", "--replace", "--from-json")]
    [InlineData("profile", "edit", "<id>", "--from-json")]
    [InlineData("profile", "show", "<id>")]
    [InlineData("profile", "refresh", "<id>", "--dry-run")]
    [InlineData("profile", "delete", "<id>")]
    [InlineData("tool", "list")]
    [InlineData("tool", "show", "<id>")]
    [InlineData("tool", "add", "[id]", "--path", "--from-json")]
    [InlineData("tool", "edit", "<id>", "--from-json")]
    [InlineData("tool", "remove", "<id>")]
    [InlineData("tool", "reset", "<id>")]
    public void ActionHelpOnlyShowsApplicableOptions(string command, string action, params string[] expected)
    {
        using var cli = new PipewrenchCli();
        string help = Help(cli, command, action, "--help");
        Assert.Contains($"pipewrench {command} {action} ", help);
        Assert.Contains("--json", help);
        Assert.Equal(command == "tool", help.Contains("-p, --profile"));
        foreach (string text in expected) Assert.Contains(text, help);
        foreach (string option in new[] { "--path", "--from-json", "--replace", "--all", "--dry-run" })
            Assert.Equal(expected.Contains(option), help.Contains(option));
        Assert.Equal(help, Help(cli, "help", command, action));
    }

    [Fact]
    public void HelpPrecedesConfigurationInputAndOutputValidation()
    {
        using var cli = new PipewrenchCli();
        var config = Directory.CreateDirectory(Path.Combine(cli.Root, ".config", "pipewrench"));
        File.WriteAllText(Path.Combine(config.FullName, "profiles.toml"), "[invalid");
        Assert.Contains("pipewrench profile create", Help(cli, "profile", "create", "--from-json", "-h"));
        Assert.Contains("pipewrench run", Help(cli, "run", "hammer", "--help", "--", "file"));
        Assert.Contains("pipewrench upack", Help(cli, "upack", "--json", "-i", "missing", "-o", "out", "--help"));
        Assert.False(Directory.Exists(Path.Combine(cli.Root, "out")));
    }

    [Theory]
    [InlineData(2, "Unknown command: missing", "missing", "--help")]
    [InlineData(2, "Unknown command: missing", "help", "missing")]
    [InlineData(1, "Unknown command: profile missing", "profile", "missing", "-h")]
    [InlineData(1, "Unknown command: tool missing", "help", "tool", "missing")]
    [InlineData(2, "Invalid or incomplete argument", "upack", "--helpful")]
    public void InvalidCommandsAndOptionsRemainErrors(int code, string message, params string[] args)
    {
        using var cli = new PipewrenchCli();
        var result = cli.Run(args);
        Assert.Equal(code, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.Contains(message, result.Stderr);
    }
}

namespace Pipewrench.Tests.Pwmv.A;

public sealed class CliTests
{
    private static string Help(Result result)
    {
        Assert.True(result.ExitCode == 0, $"Expected help, got exit {result.ExitCode}. {result.Stderr}");
        Assert.Empty(result.Stderr);
        return result.Stdout;
    }

    [Fact]
    public async Task OverviewIncludesEveryCommandAndHasEquivalentAliases()
    {
        using var sandbox = new Sandbox();
        var overview = Help(await sandbox.Cli());
        foreach (var command in "open list state capabilities inspect set step reset shot sheet close".Split())
            Assert.Contains(command, overview);
        foreach (var alias in new[] { "help", "-h", "--help" })
            Assert.Equal(overview, Help(await sandbox.Cli(alias)));
    }

    [Theory]
    [InlineData("open", "--input --output --profile --game-dir --idle-timeout")]
    [InlineData("list", "--json")]
    [InlineData("state", "--session")]
    [InlineData("capabilities", "--session")]
    [InlineData("inspect", "--filter")]
    [InlineData("set", "--view --frame --from-json --background --overlay --bodygroup")]
    [InlineData("step", "--frames --output")]
    [InlineData("reset", "--output")]
    [InlineData("shot", "--size --output")]
    [InlineData("sheet", "--views --frames --skins --size --columns --output")]
    [InlineData("close", "--session")]
    public async Task CommandHelpPrecedesConfigInputAndSessionLookup(string command, string options)
    {
        using var sandbox = new Sandbox();
        File.WriteAllText(Path.Combine(sandbox.DirectoryAt(".config/pipewrench"), "profiles.toml"), "[invalid");
        string help = Help(await sandbox.Cli("help", command));
        Assert.Contains($"pwmv {command}", help);
        Assert.Contains("--json", help);
        Assert.Contains("--help", help);
        foreach (string option in options.Split()) Assert.Contains(option, help);
        if (command is not ("open" or "list"))
        {
            Assert.Contains("--if-revision", help);
            Assert.Contains("--session", help);
        }
        Assert.Equal(help, Help(await sandbox.Cli(command, "--help")));
        Assert.Equal(help, Help(await sandbox.Cli(command, "-h")));
        if (command == "set")
            Assert.Equal(help, Help(await sandbox.Cli("set", "-s", "missing", "--from-json", "--json", "--help")));
    }

    [Fact]
    public async Task EmptyListIsAnArrayWithoutAnyBackend()
    {
        using var sandbox = new Sandbox();
        Assert.Empty((await sandbox.Cli("list", "--json")).Json().EnumerateArray());
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("open")]
    [InlineData("open -i")]
    [InlineData("open -i one.mdl --input two.mdl")]
    [InlineData("open -i one.mdl --idle-timeout -1")]
    [InlineData("open -i one.mdl --test-mesh")]
    [InlineData("list --if-revision 1")]
    [InlineData("list --helpful")]
    [InlineData("state")]
    [InlineData("capabilities")]
    [InlineData("inspect bones")]
    [InlineData("set --yaw 45")]
    [InlineData("step")]
    [InlineData("reset")]
    [InlineData("shot")]
    [InlineData("sheet --skins 0,1")]
    [InlineData("close")]
    public async Task InvalidSyntaxProducesOneMachineReadableError(string command)
    {
        using var sandbox = new Sandbox();
        (await sandbox.Cli([.. command.Split(), "--json"])).Error(2);
    }

    [Fact]
    public async Task UnknownSessionDoesNotStartAReplacementOrRequireARenderer()
    {
        using var sandbox = new Sandbox();
        var error = (await sandbox.Cli("state", "-s", "mv_7k4p9c", "--json")).Error(1, "session_not_found");
        Assert.Equal("mv_7k4p9c", error.GetProperty("session").GetString());
        Assert.Empty((await sandbox.Cli("list", "--json")).Json().EnumerateArray());
    }

    [Fact]
    public async Task TextDiagnosticsStayOnStderr()
    {
        using var sandbox = new Sandbox();
        var result = await sandbox.Cli("state");
        Assert.Equal(2, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.False(string.IsNullOrWhiteSpace(result.Stderr));
    }
}

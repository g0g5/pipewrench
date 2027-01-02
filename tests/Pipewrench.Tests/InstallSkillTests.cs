namespace Pipewrench.Tests;

public sealed class InstallSkillTests
{
    [Theory]
    [InlineData(false, ".agents")]
    [InlineData(false, ".codex", "--agent", "codex")]
    [InlineData(true, ".agents", "--global")]
    [InlineData(true, ".claude", "--global", "--agent", "claude")]
    [InlineData(true, ".my-agent", "--agent", "my-agent", "--global")]
    public void InstallsEmbeddedSkillInSelectedDirectory(bool global, string directory, params string[] options)
    {
        using var cli = new PipewrenchCli();
        string home = Path.Combine(cli.Root, "user home");
        cli.Environment["USERPROFILE"] = home;
        cli.Environment["HOME"] = home;
        string path = Path.Combine(global ? home : cli.Root, directory, "skills", "pipewrench", "SKILL.md");

        var result = cli.Run(["install-skill", .. options]);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains(path, result.Stdout);
        Assert.Equal(path, Assert.Single(Directory.GetFiles(cli.Root, "*", SearchOption.AllDirectories)));
        string skill = File.ReadAllText(path).ReplaceLineEndings("\n");
        Assert.StartsWith("---\nname: pipewrench\ndescription: ", skill);
        foreach (var command in new[] { "profile", "tool", "run", "upack", "decompile" })
            Assert.Contains($"pipewrench {command} ", skill);
    }

    [Fact]
    public void ReinstallReplacesOnlySkillFile()
    {
        using var cli = new PipewrenchCli();
        string directory = Directory.CreateDirectory(Path.Combine(cli.Root, ".agents", "skills", "pipewrench")).FullName;
        string skill = Path.Combine(directory, "SKILL.md");
        string notes = Path.Combine(directory, "notes.md");
        File.WriteAllText(skill, "old version");
        File.WriteAllText(notes, "local notes");

        Assert.Equal(0, cli.Run("install-skill").ExitCode);
        Assert.Contains("name: pipewrench", File.ReadAllText(skill));
        Assert.Equal("local notes", File.ReadAllText(notes));
    }

    [Theory]
    [InlineData("--unknown")]
    [InlineData("--global", "--global")]
    [InlineData("--agent")]
    [InlineData("--agent", "--global")]
    [InlineData("--agent", "codex", "--agent", "claude")]
    [InlineData("--agent", "..")]
    [InlineData("--agent", "nested/name")]
    [InlineData("--agent", @"nested\name")]
    public void RejectsInvalidArgumentsBeforeWriting(params string[] options)
    {
        using var cli = new PipewrenchCli();
        var result = cli.Run(["install-skill", .. options]);
        Assert.Equal(2, result.ExitCode);
        Assert.NotEmpty(result.Stderr);
        Assert.Empty(Directory.GetFileSystemEntries(cli.Root));
    }
}

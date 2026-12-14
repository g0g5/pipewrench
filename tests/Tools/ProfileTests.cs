using System.Diagnostics;
using System.Text.Json;

namespace Pipewrench.Tests.Tools;

public sealed class ProfileTests : ToolScenario
{
    [Fact]
    public async Task EditWaitingForInputCannotOverwriteConcurrentlyCreatedProfile()
    {
        Create();
        var start = new ProcessStartInfo("dotnet")
        {
            ArgumentList = { Path.Combine(AppContext.BaseDirectory, "pipewrench.dll"), "profile", "edit", "mod", "--from-json" },
            WorkingDirectory = Cli.Root,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
        start.Environment["USERPROFILE"] = start.Environment["HOME"] = Cli.Root;
        start.Environment["SteamPath"] = Steam;
        using var edit = Process.Start(start)!;
        var stderr = edit.StandardError.ReadToEndAsync();
        var stdout = edit.StandardOutput.ReadToEndAsync();
        var timeout = TimeSpan.FromSeconds(15);
        try
        {
            // Exceed the Windows anonymous pipe buffer so this write requires a reader.
            // Keep the JSON incomplete until the second process has committed its change.
            await edit.StandardInput.WriteAsync("{" + new string(' ', 1024 * 1024)).WaitAsync(timeout);
            Create("later");
            var later = Show("later");
            var committed = File.ReadAllText(Config);
            edit.StandardInput.Write("\"name\":\"Development\"}");
            edit.StandardInput.Close();
            await edit.WaitForExitAsync().WaitAsync(timeout);
            var result = new Result(edit.ExitCode, await stdout, await stderr);

            Assert.True(JsonElement.DeepEquals(later, Show("later")));
            if (result.ExitCode == 0)
            {
                var mod = Assert.Single(Json("profile").EnumerateArray(), p => p.GetProperty("id").GetString() == "mod");
                Assert.Equal("Development", mod.GetProperty("name").GetString());
            }
            else
            {
                Assert.Matches("(?i)concurrent|conflict|changed|modified|another process", result.Stderr);
                Assert.Equal(committed, File.ReadAllText(Config));
            }
        }
        finally
        {
            if (!edit.HasExited) edit.Kill(entireProcessTree: true);
        }
    }

    [Fact]
    public void FullManualImportKeepsSparseToolOverridesAndDoesNotProbe()
    {
        Detectable("hammer");
        Detectable("hlmv");
        Write(new
        {
            id = "legacy",
            template = (string?)null,
            snapshot = new
            {
                name = "Legacy", engine = "goldsrc", installDir = Game,
                builtins = new
                {
                    hammer = new
                    {
                        path = @"bin\hammer.exe", name = "Editor", mode = "detach",
                        args = new[] { "old" }, env = new { ORIGINAL = "1" }
                    }
                }
            },
            overrides = new { builtins = new { hammer = new { mode = "wait" } } },
            customTools = new { }
        }, "profile", "create");
        Assert.Equal("goldsrc", Show("legacy").GetProperty("snapshot").GetProperty("engine").GetString());
        Assert.Single(Json("tool", "list", "-p", "legacy").EnumerateArray());
        var edit = """{"args":[],"env":{"NEW":"2"}}""";
        Success(Cli.RunWithInput(edit, "tool", "edit", "hammer", "-p", "legacy", "--from-json"));
        var shown = Json("tool", "show", "hammer", "-p", "legacy");
        Assert.Contains("wait", shown.GetRawText());
        var plan = Preview("hammer", "legacy");
        Assert.Empty(plan.GetProperty("args").EnumerateArray());
        Assert.Equal("1", plan.GetProperty("env").GetProperty("ORIGINAL").GetString());
        Assert.Equal("2", plan.GetProperty("env").GetProperty("NEW").GetString());
        Assert.Equal("wait", plan.GetProperty("mode").GetString());
        Success(Cli.Run("tool", "reset", "hammer", "-p", "legacy"));
        var reset = Preview("hammer", "legacy");
        Assert.Equal("old", reset.GetProperty("args")[0].GetString());
        Assert.Equal("detach", reset.GetProperty("mode").GetString());
        Assert.False(reset.GetProperty("env").TryGetProperty("NEW", out _));
    }

    [Fact]
    public void ManualProfilePersistsUntilExplicitlyDeleted()
    {
        Assert.Contains("profile", Success(Cli.Run("profile")).Stdout);
        Assert.Empty(Json("profile", "list").EnumerateArray());
        var hammer = Detectable("hammer");
        Detectable("studiomdl");
        Detectable("unrelated");
        Create();

        Assert.Contains("mod", File.ReadAllText(Config));
        Assert.False(File.ReadAllText(Config).TrimStart().StartsWith('{'));
        var profile = Show();
        Assert.Equal(JsonValueKind.Null, profile.GetProperty("template").ValueKind);
        var tools = profile.GetProperty("snapshot").GetProperty("builtins");
        Assert.Equal(2, tools.EnumerateObject().Count());
        Assert.Equal("detach", tools.GetProperty("hammer").GetProperty("mode").GetString());
        Assert.Equal("wait", tools.GetProperty("studiomdl").GetProperty("mode").GetString());

        Write(new { name = "Development" }, "profile", "edit", "mod");
        var entry = Assert.Single(Json("profile").EnumerateArray());
        Assert.Equal("mod", entry.GetProperty("id").GetString());
        Assert.Equal("Development", entry.GetProperty("name").GetString());
        Assert.Equal(Game, entry.GetProperty("installDir").GetString());
        Assert.Equal("source", entry.GetProperty("engine").GetString());
        Assert.Equal(2, Json("tool", "list", "--profile", "mod").GetArrayLength());

        Success(Cli.Run("profile", "delete", "mod"));
        Assert.Empty(Json("profile").EnumerateArray());
        Assert.True(File.Exists(hammer));
        Failure(Cli.RunWithInput("""{"name":"new"}""", "profile", "edit", "mod", "--from-json"), "mod");
    }

    [Fact]
    public void ChangingManualInstallDirectoryReprobesWithoutLosingCustomTools()
    {
        Detectable("hammer");
        Create();
        Success(Cli.Run("tool", "add", "viewer", "-p", "mod", "--path", "viewer.exe"));
        var next = Directory.CreateDirectory(Path.Combine(Cli.Root, "Other", "bin")).Parent!.FullName;
        File.WriteAllText(Path.Combine(next, "bin", "hlmv.exe"), "");
        Write(new { installDir = next }, "profile", "edit", "mod");
        var profile = Show();
        var builtins = profile.GetProperty("snapshot").GetProperty("builtins");
        Assert.Equal("hlmv", Assert.Single(builtins.EnumerateObject()).Name);
        Assert.Equal("viewer.exe", profile.GetProperty("customTools").GetProperty("viewer").GetProperty("path").GetString());
    }

    [Fact]
    public void ManualRefreshRetainsDormantOverridesAndRejectsCollisionsAtomically()
    {
        Create();
        var hammer = Detectable("hammer");
        var initial = Show();
        Success(Cli.Run("profile", "scan", "--all"));
        Assert.Contains("hammer", Success(Cli.Run("profile", "refresh", "mod", "--dry-run")).Stdout);
        Assert.True(JsonElement.DeepEquals(initial, Show()));
        Success(Cli.Run("profile", "refresh", "mod"));
        Write(new { mode = "wait" }, "tool", "edit", "hammer", "-p", "mod");

        File.Delete(hammer);
        Success(Cli.Run("profile", "refresh", "mod"));
        Assert.Empty(Json("tool", "list", "-p", "mod").EnumerateArray());
        Detectable("hammer");
        Success(Cli.Run("profile", "refresh", "mod"));
        Assert.Equal("wait", Preview("hammer").GetProperty("mode").GetString());

        Success(Cli.Run("tool", "add", "hlmv", "-p", "mod", "--path", hammer));
        var stored = File.ReadAllText(Config);
        Detectable("hlmv");
        Detectable("studiomdl");
        var plan = Cli.Run("profile", "refresh", "mod", "--dry-run");
        Assert.Contains("hlmv", plan.Stdout + plan.Stderr);
        Failure(Cli.Run("profile", "refresh", "mod"), "hlmv");
        Assert.Equal(stored, File.ReadAllText(Config));
    }

    [Fact]
    public void SharedExecutableHasIndependentSettingsAndRequiresUnambiguousSelection()
    {
        var path = Detectable("crowbar");
        foreach (var id in new[] { "one", "two" })
        {
            Create(id);
            Success(Cli.Run("tool", "add", "crowbar", "-p", id, "--path", path));
        }
        var original = Preview("crowbar", "two");
        Failure(Cli.Run("run", "crowbar", "--dry-run"), "-p");
        Write(new { args = new[] { "one" }, mode = "detach" }, "tool", "edit", "crowbar", "-p", "one");
        Assert.Equal("one", Preview("crowbar", "one").GetProperty("args")[0].GetString());
        Failure(Cli.Run("tool", "reset", "crowbar", "-p", "one"), "builtin");
        Success(Cli.Run("tool", "remove", "crowbar", "-p", "one"));
        Assert.True(File.Exists(path));
        Assert.True(JsonElement.DeepEquals(original, Json("run", "crowbar", "--dry-run")));
    }

    [Fact]
    public void InvalidWritesNeverReplaceTheStoredProfile()
    {
        var path = Detectable("hammer");
        Create();
        var stored = File.ReadAllText(Config);
        Failure(Cli.Run("tool", "add", "hammer", "-p", "mod", "--path", path), "hammer");
        Failure(Cli.Run("tool", "remove", "hammer", "-p", "mod"), "custom");
        Failure(Cli.RunWithInput(Show().GetRawText(), "profile", "create", "--from-json"), "mod");
        Failure(Cli.RunWithInput("""{"id":"other"}""", "profile", "edit", "mod", "--from-json"), "id");
        Failure(Cli.RunWithInput("""{"engine":"other"}""", "profile", "edit", "mod", "--from-json"), "engine");
        Failure(Cli.RunWithInput("""{"mode":"slow"}""", "tool", "edit", "hammer", "-p", "mod", "--from-json"), "mode");
        Failure(Cli.RunWithInput("""{"args":"-a"}""", "tool", "edit", "hammer", "-p", "mod", "--from-json"), "args");
        Failure(Cli.RunWithInput("""{"id":"x","path":"x.exe"}""", "tool", "add", "y", "-p", "mod", "--from-json"), "id");
        Assert.Equal(stored, File.ReadAllText(Config));
    }

    [Fact]
    public void IncompleteNoninteractiveCommandsGiveActionableErrors()
    {
        Failure(Cli.Run("profile", "create", "--json"), "--from-json");
        Failure(Cli.Run("run", "hammer", "-p", "missing"), "profile list");
        Create();
        Failure(Cli.Run("tool", "list", "--json"), "-p");
        Failure(Cli.Run("tool", "add", "x", "-p", "mod"), "--path");
        Failure(Cli.Run("run", "missing", "-p", "mod"), "tool list");
        Failure(Cli.Run("run", "--dry-run", "--json"), "-p");
    }
}

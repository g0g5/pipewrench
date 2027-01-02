using System.Text.Json;
using Pipewrench.Tools;

namespace Pipewrench.Tests.Tools;

public sealed class LaunchTests : ToolScenario
{
    private static string PowerShell => Environment.GetEnvironmentVariable("PATH")!
        .Split(Path.PathSeparator)
        .Select(dir => Path.Combine(dir, "pwsh.exe"))
        .First(File.Exists);

    [Fact]
    public void PreviewExpandsVariablesMergesEnvironmentAndPreservesArgumentBoundaries()
    {
        Create();
        var exe = Detectable("mod");
        Write(new
        {
            id = "build",
            path = @"bin\${profileId}.exe",
            workingDir = "${toolDir}",
            args = new[] { "remove", "me" },
            env = new { ROOT = "${installDir}", KEEP = "${profileId}", BIN = "old" }
        }, "tool", "add", "-p", "mod");
        Write(new { args = new[] { "${toolDir}", "${profileId}", "a b" }, env = new { BIN = "${toolDir}" } },
            "tool", "edit", "build", "-p", "mod");
        var launch = Success(Cli.Run("run", "build", "--dry-run", "--json", "--", "--json", "--wait", "-h", "--help", "", "a\"b")).Json;
        var bin = Path.GetDirectoryName(exe)!;
        Assert.Equal(exe, launch.GetProperty("path").GetString());
        Assert.Equal(bin, launch.GetProperty("workingDir").GetString());
        Assert.Equal("wait", launch.GetProperty("mode").GetString());
        Assert.Equal(new[] { bin, "mod", "a b", "--json", "--wait", "-h", "--help", "", "a\"b" },
            launch.GetProperty("args").Deserialize<string[]>());
        var env = launch.GetProperty("env");
        Assert.Equal(3, env.EnumerateObject().Count());
        Assert.Equal(bin, env.GetProperty("BIN").GetString());
        Assert.Equal("mod", env.GetProperty("KEEP").GetString());
        Assert.Equal(Game, env.GetProperty("ROOT").GetString());
        var once = Cli.Run("run", "build", "--dry-run", "--json", "--no-default-args", "--", "only");
        Assert.Equal(new[] { "only" }, Success(once).Json.GetProperty("args").Deserialize<string[]>());
        Assert.Equal(3, Preview("build").GetProperty("args").GetArrayLength());
        Failure(Cli.Run("run", "build", "--wait", "--detach", "--dry-run"), "--detach");
    }

    [Fact]
    public void QuickAddDefaultsToWaitAndStatusReflectsLiveFiles()
    {
        Create();
        var path = Detectable("helper");
        Success(Cli.Run("tool", "add", "helper", "-p", "mod", "--path", @"bin\helper.exe"));
        var ready = Assert.Single(Json("tool", "list", "-p", "mod").EnumerateArray());
        Assert.Equal("helper", ready.GetProperty("name").GetString());
        Assert.Contains("Ready", ready.GetRawText(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("custom", ready.GetRawText(), StringComparison.OrdinalIgnoreCase);
        var plan = Preview("helper");
        Assert.Equal("wait", plan.GetProperty("mode").GetString());
        Assert.Equal(Path.GetDirectoryName(path), plan.GetProperty("workingDir").GetString());
        Assert.NotEqual(0, Cli.Run("run", "helper", "--detach").ExitCode);
        File.Delete(path);
        Assert.Contains("Missing", Success(Cli.Run("tool", "list", "-p", "mod")).Stdout, StringComparison.OrdinalIgnoreCase);
        Failure(Cli.Run("run", "helper"), path);
    }

    [Fact]
    public void ExplicitWaitConnectsAllStreamsAndReturnsChildExitCode()
    {
        Create();
        Cli.Environment["PW_PARENT"] = "inherited";
        Cli.Environment["PW_VALUE"] = "old";
        var script = Path.Combine(Game, "test script.ps1");
        File.WriteAllText(script, """
            [Console]::WriteLine([Console]::ReadLine())
            [Console]::WriteLine([Environment]::CurrentDirectory)
            [Console]::WriteLine("$env:PW_PARENT|$env:PW_VALUE")
            [Console]::WriteLine(($args -join '|'))
            [Console]::Error.WriteLine('child stderr')
            exit 37
            """);
        Write(new
        {
            path = PowerShell, mode = "detach", workingDir = "${installDir}",
            args = new[] { "-NoProfile", "-File", script, "default value" },
            env = new { PW_VALUE = "${profileId}" }
        }, "tool", "add", "probe", "-p", "mod");
        var result = Cli.RunWithInput("input line\n", "run", "probe", "--wait", "--", "--detach", "a b", "", "end");
        Assert.Equal(37, result.ExitCode);
        Assert.Equal(new[] { "input line", Game, "inherited|mod", "default value|--detach|a b||end" },
            result.Stdout.TrimEnd().Split(Environment.NewLine));
        Assert.Equal("child stderr", result.Stderr.Trim());
        Assert.Equal("detach", Preview("probe").GetProperty("mode").GetString());
    }

    [Fact]
    public async Task ConcurrentDetachedLaunchesReturnWhileAllChildrenAreRunning()
    {
        var script = Path.Combine(Game, "parallel.ps1");
        File.WriteAllText(script, """
            $id = $args[0]
            Set-Content "started-$id" $PID
            $deadline = [DateTime]::UtcNow.AddSeconds(15)
            while (!(Test-Path release) -and [DateTime]::UtcNow -lt $deadline) {
                Start-Sleep -Milliseconds 50
            }
            Set-Content "finished-$id" 'done'
            """);
        const int count = 4;
        bool AllPresent(string prefix) => Directory.GetFiles(Game, prefix + "-*").Length == count;
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var starts = Enumerable.Range(0, count).Select(async id =>
        {
            var launch = new Launch(PowerShell, Game, ["-NoProfile", "-File", script, id.ToString()], [], "detach");
            await ready.Task.ConfigureAwait(false);
            return launch.Start();
        }).ToArray();

        try
        {
            ready.SetResult();
            var results = await Task.WhenAll(starts).WaitAsync(TimeSpan.FromSeconds(10));
            Assert.All(results, code => Assert.Equal(0, code));
            Assert.True(SpinWait.SpinUntil(() => AllPresent("started"), TimeSpan.FromSeconds(10)));
            Assert.Empty(Directory.GetFiles(Game, "finished-*"));
        }
        finally
        {
            File.WriteAllText(Path.Combine(Game, "release"), "");
        }
        Assert.True(SpinWait.SpinUntil(() => AllPresent("finished"), TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public void ExplicitDetachReturnsBeforeChildFinishesAndPreviewDoesNotStartIt()
    {
        Create();
        var script = Path.Combine(Game, "barrier.ps1");
        File.WriteAllText(script, """
            Set-Content started $PID
            $deadline = [DateTime]::UtcNow.AddSeconds(12)
            while (!(Test-Path release) -and [DateTime]::UtcNow -lt $deadline) {
                Start-Sleep -Milliseconds 50
            }
            Set-Content finished 'done'
            exit 17
            """);
        Write(new
        {
            path = PowerShell, mode = "wait", workingDir = Game,
            args = new[] { "-NoProfile", "-File", script }
        }, "tool", "add", "probe", "-p", "mod");
        var started = Path.Combine(Game, "started");
        var finished = Path.Combine(Game, "finished");
        Assert.Equal("wait", Preview("probe").GetProperty("mode").GetString());
        Assert.False(File.Exists(started));
        try
        {
            Success(Cli.Run("run", "probe", "--detach"));
            Assert.True(SpinWait.SpinUntil(() => File.Exists(started), TimeSpan.FromSeconds(10)));
            Assert.False(File.Exists(finished));
        }
        finally
        {
            File.WriteAllText(Path.Combine(Game, "release"), "");
        }
        Assert.True(SpinWait.SpinUntil(() => File.Exists(finished), TimeSpan.FromSeconds(10)));
        Assert.Equal("wait", Preview("probe").GetProperty("mode").GetString());
    }
}

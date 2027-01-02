using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Pwmv.Tests.Cli;

// Each sandbox has a private registry, temp directory and working directories. All calls
// use ArgumentList so the model/output names reach the CLI without shell quoting.
internal sealed class Sandbox : IDisposable
{
    private static readonly string HostAssembly = typeof(TestHost).Assembly.Location;
    public string Root { get; } = Directory.CreateTempSubdirectory("pwmv-at-").FullName;
    public string InRoot(string path) => Path.Combine(Root, path);
    public string DirectoryAt(string name) => Directory.CreateDirectory(InRoot(name)).FullName;

    public Task<Result> Cli(params string[] args) => Invoke("pwmv.dll", Root, "", args);

    public Task<Result> Consumer(params string[] args) => Invoke(HostAssembly, Root, "", args, consumer: true);

    public Sandbox() => Touch("running");
    public bool UseWarp { get; init; }
    public string Model => Path.Combine(Root, "模型 目录", "演示 [1].mdl");
    public string Id { get; private set; } = "";
    public string Worker => InRoot("worker");

    public Task<Result> Host(string[] args, string? input = "", string? cwd = null, string? cancel = null) =>
        Invoke(HostAssembly, cwd ?? Root, input, [.. args, "--json"], cancel);

    public Task<Result> Request(string command, params string[] args) => Host([command, .. args, "-s", Id]);

    public async Task<JsonElement> Open(string? input = "", params string[] options)
    {
        DirectoryAt("模型 目录");
        var result = (await Host(["open", "-i", Path.GetRelativePath(Root, Model), .. options], input)).Json();
        Id = result.GetProperty("session").GetString()!;
        Assert.False(string.IsNullOrWhiteSpace(Id));
        Assert.Equal(1, result.Revision());
        return result;
    }

    public async Task<JsonElement> Ok(string command, params string[] args)
    {
        var result = (await Request(command, args)).Json();
        Assert.Equal(command, result.GetProperty("command").GetString());
        Assert.Equal(Id, result.GetProperty("session").GetString());
        return result;
    }

    public async Task<JsonElement> State(int revision)
    {
        var state = await Ok("state");
        Assert.Equal(revision, state.Revision());
        return state.GetProperty("settings");
    }

    public async Task WaitFor(string marker, Task<Result>? pending = null)
    {
        var timer = Stopwatch.StartNew();
        while (!File.Exists(InRoot(marker)))
        {
            if (pending?.IsCompleted == true)
            {
                var result = await pending;
                Assert.Fail($"Request ended before {marker}, exit {result.ExitCode}. {result.Stdout} {result.Stderr}");
            }
            Assert.True(timer.Elapsed < TimeSpan.FromSeconds(10), $"Timed out waiting for {marker}.");
            await Task.Delay(20);
        }
    }

    public void Touch(string name) => File.WriteAllText(InRoot(name), "");

    private async Task<Result> Invoke(string entry, string cwd, string? input, string[] args, string? cancel = null, bool consumer = false)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = cwd,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var key in new[] { "HOME", "USERPROFILE", "LOCALAPPDATA", "APPDATA", "TEMP", "TMP" })
            start.Environment[key] = Root;
        if (entry == HostAssembly)
        {
            start.Environment[TestHost.Home] = Root;
            if (consumer) start.Environment[TestHost.Consumer] = "1";
            start.Environment[TestHost.Cancel] = cancel;
            start.Environment[TestHost.Warp] = UseWarp ? "1" : "0";
        }
        start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, entry));
        foreach (var arg in args) start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        try
        {
            if (input != null)
            {
                await process.StandardInput.WriteAsync(input);
                process.StandardInput.Close();
            }
            await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30));
            await Task.WhenAll(stdout, stderr).WaitAsync(TimeSpan.FromSeconds(3));
            if (input == null && process.ExitCode == 0)
            {
                // The CLI is gone. Even stdin must have zero readers while the server is alive.
                Assert.ThrowsAny<IOException>(() =>
                {
                    using var writer = process.StandardInput;
                    writer.Write('x');
                    writer.Flush(); // a one-byte write to FileStream alone stays buffered on Windows
                });
            }
            return new(process.ExitCode, await stdout, await stderr);
        }
        catch (TimeoutException)
        {
            if (!process.HasExited) process.Kill();
            throw new TimeoutException($"CLI or redirected streams did not close for {entry} {string.Join(' ', args)}.");
        }
    }

    public void Dispose()
    {
        File.Delete(InRoot("running"));
        for (int retry = 0; ; retry++)
        {
            try { Directory.Delete(Root, true); return; }
            catch (IOException) when (retry < 50) { Thread.Sleep(40); }
        }
    }
}

internal static class Response
{
    public static int Revision(this JsonElement json) => json.GetProperty("revision").GetInt32();

    public static string Image(this JsonElement json, int width = 1024, int height = 1024)
    {
        var image = json.GetProperty("image");
        Assert.Equal(width, image.GetProperty("width").GetInt32());
        Assert.Equal(height, image.GetProperty("height").GetInt32());
        var path = image.GetProperty("path").GetString()!;
        Assert.True(Path.IsPathFullyQualified(path), path);
        Assert.True(new FileInfo(path).Length > 0);
        return path;
    }

    public static JsonElement Json(this Result result, int expected = 0)
    {
        Assert.True(result.ExitCode == expected,
            $"Expected exit {expected}, got {result.ExitCode}. stdout={result.Stdout} stderr={result.Stderr}");
        Assert.False(string.IsNullOrWhiteSpace(result.Stdout), $"Expected a JSON response. stderr={result.Stderr}");
        return result.Json;
    }

    public static JsonElement Error(this Result result, int exit, string? code = null)
    {
        var json = result.Json(exit);
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("error").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("code").GetString()));
        if (code != null) Assert.Equal(code, json.GetProperty("code").GetString());
        return json;
    }
}

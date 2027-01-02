using System.Diagnostics;
using System.Text.Json;

namespace Pipewrench.Testing;

public sealed record Result(int ExitCode, string Stdout, string Stderr)
{
    public JsonElement Json => JsonSerializer.Deserialize<JsonElement>(Stdout);
}

public sealed class PipewrenchCli : IDisposable
{
    public string Root { get; } = Directory.CreateTempSubdirectory("pipewrench-").FullName;
    public Dictionary<string, string> Environment { get; } = new();

    public Result Run(params string[] args) => RunWithInput("", args);

    public Result RunWithInput(string stdin, params string[] args)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Root,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.Environment["USERPROFILE"] = Root;
        start.Environment["HOME"] = Root;
        foreach (var (name, value) in Environment) start.Environment[name] = value;
        start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "pipewrench.dll"));
        foreach (var arg in args) start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        process.StandardInput.Write(stdin);
        process.StandardInput.Close();
        if (!process.WaitForExit(30000))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("CLI did not exit: " + string.Join(" ", args));
        }
        return new(process.ExitCode, stdout.GetAwaiter().GetResult(), stderr.GetAwaiter().GetResult());
    }

    public void Dispose() => Directory.Delete(Root, recursive: true);
}

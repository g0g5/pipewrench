using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Pwmv.Tests.Cli;

namespace Pwmv.Tests.Release;

// A fresh home, registry, temp and current directory per case. Never put the SDK,
// checkout, global tools, or an installed game's search path in the child PATH.
internal sealed class InstalledCli(string kind, string id, string scenario)
{
    private readonly string executable = Path.Combine(Release.Folder(kind), id + ".exe");
    internal readonly string Work = Directory.CreateDirectory(Path.Combine(Release.Root, "工作 目录", kind,
        scenario + "-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    internal string At(string name) => Path.Combine(Work, name);
    internal string MakeDirectory(string name) => Directory.CreateDirectory(At(name)).FullName;

    internal async Task<Result> Run(params string[] args)
    {
        var start = new ProcessStartInfo(executable)
        {
            WorkingDirectory = Work, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
        };
        start.Environment.Clear();
        foreach (var key in new[] { "SystemRoot", "windir", "ComSpec", "SystemDrive", "ProgramFiles", "ProgramData", "PROCESSOR_ARCHITECTURE" })
            start.Environment[key] = Environment.GetEnvironmentVariable(key);
        foreach (var key in new[] { "HOME", "USERPROFILE", "APPDATA", "LOCALAPPDATA", "TEMP", "TMP", "DOTNET_CLI_HOME" })
            start.Environment[key] = Work;
        start.Environment["PATH"] = Environment.SystemDirectory;
        if (kind is not (Release.Tool or Release.Framework))
            start.Environment["DOTNET_ROOT"] = start.Environment["DOTNET_ROOT_X64"] = At("no-shared-runtime");
        foreach (string arg in args) start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        try
        {
            await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(40));
            await Task.WhenAll(output, error).WaitAsync(TimeSpan.FromSeconds(5));
        }
        catch (TimeoutException)
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            throw new TimeoutException($"{executable} {string.Join(' ', args)} or its redirected streams did not close");
        }
        var result = new Result(process.ExitCode, await output, await error);
        File.AppendAllText(At("commands.jsonl"), JsonSerializer.Serialize(new { executable, args, result.ExitCode, result.Stdout, result.Stderr }) + "\n");
        return result;
    }

    internal async Task<JsonElement> Ok(params string[] args) => (await Run([.. args, "--json"])).Json();

    internal Process InspectWorker(string session)
    {
        string path = At($"pwmv/sessions/{session}.json");
        var registration = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(path));
        Assert.Equal(session, registration.GetProperty("session").GetString());
        var worker = Process.GetProcessById(registration.GetProperty("pid").GetInt32());
        try
        {
            Assert.Equal(registration.GetProperty("startTime").GetInt64(), worker.StartTime.ToUniversalTime().Ticks);
            string[] modules = worker.Modules.Cast<ProcessModule>().Select(m => m.FileName).Order().ToArray();
            File.WriteAllLines(At("modules.txt"), modules);
            string install = Release.Folder(kind) + Path.DirectorySeparatorChar;
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows) + Path.DirectorySeparatorChar;
            string dotnet = Path.GetFullPath("../../..", RuntimeEnvironment.GetRuntimeDirectory()) + Path.DirectorySeparatorChar;
            foreach (string module in modules)
            {
                Release.CheckDependency(module);
                Assert.True(module.StartsWith(install, StringComparison.OrdinalIgnoreCase) ||
                    module.StartsWith(windows, StringComparison.OrdinalIgnoreCase) ||
                    (kind == Release.Tool && module.StartsWith(dotnet, StringComparison.OrdinalIgnoreCase)),
                    $"Unexpected module outside Windows, installation and allowed runtime: {module}");
            }
            Assert.Contains(modules, p => p.EndsWith("\\d3d11.dll", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(modules, p => p.EndsWith("\\coreclr.dll", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(modules, p => p.Equals(Path.Combine(Release.Payload(kind, id), "Pwmv.Core.dll"), StringComparison.OrdinalIgnoreCase));
            return worker;
        }
        catch { worker.Dispose(); throw; }
    }
}

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Pipewrench.Tools;

public sealed record Launch(string Path, string WorkingDir, string[] Args, Dictionary<string, string> Env, string Mode)
{
    public static Launch Resolve(Profile profile, Tool tool, string[]? extra = null, bool skipArgs = false, string? mode = null)
    {
        tool.Validate(partial: false);
        if (mode is not (null or "wait" or "detach")) throw new ArgumentException("Expected wait or detach.", nameof(mode));
        string install = profile.Directory();
        string? bin = null;
        string Expand(string text) => Regex.Replace(text, @"\$\{(installDir|profileId|toolDir)\}", match =>
            match.Groups[1].Value switch
            {
                "installDir" => install,
                "profileId" => profile.Id,
                _ => bin!
            });
        string Full(string path) => System.IO.Path.GetFullPath(Expand(path), install);
        var exe = Full(tool.Path!);
        bin = System.IO.Path.GetDirectoryName(exe) ?? throw new InvalidDataException($"Invalid path: {exe}");
        var args = skipArgs ? [] : tool.Args ?? [];
        return new(exe, tool.WorkingDir == null ? bin : Full(tool.WorkingDir),
            [.. args.Select(Expand), .. extra ?? []],
            (tool.Env ?? []).ToDictionary(pair => pair.Key, pair => Expand(pair.Value)), mode ?? tool.Mode ?? "wait");
    }

    /// <summary>Cancellation while waiting leaves the child process running.</summary>
    public int Start(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (!File.Exists(Path)) throw new FileNotFoundException($"Executable not found: {Path}");
        if (!Directory.Exists(WorkingDir)) throw new DirectoryNotFoundException($"Working directory not found: {WorkingDir}");
        var detach = Mode == "detach";
        // A detached tool must not keep the caller's redirected stdin/stdout/stderr alive.
        var start = new ProcessStartInfo(Path)
        {
            UseShellExecute = false, WorkingDirectory = WorkingDir,
            RedirectStandardInput = detach, RedirectStandardOutput = detach, RedirectStandardError = detach,
            CreateNoWindow = detach
        };
        foreach (var arg in Args) start.ArgumentList.Add(arg);
        foreach (var (name, value) in Env) start.Environment[name] = value;
        using var child = detach ? StartDetached(start, token) : Process.Start(start)!;
        if (detach) return 0;
        if (token.CanBeCanceled) child.WaitForExitAsync(token).GetAwaiter().GetResult();
        else child.WaitForExit();
        return child.ExitCode;
    }

    // Windows also inherits the original handles behind a redirected console, even when
    // Process.Start creates new pipes. Keep those originals out of the detached process.
    private static readonly Lock StandardHandles = new();

    private static Process StartDetached(ProcessStartInfo start, CancellationToken token)
    {
        // The inheritance flags are process-wide. Restore them before another launch inspects them.
        using var scope = StandardHandles.EnterScope();
        token.ThrowIfCancellationRequested();
        const uint inherit = 1;
        var changed = new List<nint>();
        try
        {
            foreach (int id in new[] { -10, -11, -12 }) // STD_INPUT, STD_OUTPUT, STD_ERROR
            {
                var handle = GetStdHandle(id);
                if (GetHandleInformation(handle, out uint flags) && (flags & inherit) != 0)
                {
                    if (!SetHandleInformation(handle, inherit, 0))
                        throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                    changed.Add(handle);
                }
            }
            return Process.Start(start)!;
        }
        finally
        {
            foreach (var handle in changed) SetHandleInformation(handle, inherit, inherit);
        }
    }

    [DllImport("kernel32.dll")]
    private static extern nint GetStdHandle(int id);

    [DllImport("kernel32.dll")]
    private static extern bool GetHandleInformation(nint handle, out uint flags);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetHandleInformation(nint handle, uint mask, uint flags);
}

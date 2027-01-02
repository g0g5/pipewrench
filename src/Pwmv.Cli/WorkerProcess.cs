using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Pwmv.Cli;

internal static class WorkerProcess
{
    internal const string Argument = "--session-worker";

    // CreateProcess with inheritance disabled also isolates stdin when the caller
    // itself was launched with redirected handles. CREATE_NO_WINDOW detaches the console.
    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInfo
    {
        public int Size;
        public nint Reserved, Desktop, Title;
        public int X, Y, Width, Height, CharsX, CharsY, Fill, Flags;
        public short Show, Count;
        public nint Bytes, Input, Output, Error;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInfo
    {
        public nint Process, Thread;
        public int Pid, Tid;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateProcessW(string application, [In, Out] char[] commandLine,
        nint processAttributes, nint threadAttributes, bool inheritHandles, int flags, nint environment,
        string directory, ref StartupInfo startup, out ProcessInfo info);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);

    internal static Process Launch(string id)
    {
        const int CreateNoWindow = 0x08000000;
        string exe = Environment.ProcessPath!;
        // Under the dotnet host, argv[0] identifies the managed entry point.
        string entry = Path.GetFileNameWithoutExtension(exe).Equals("dotnet", StringComparison.OrdinalIgnoreCase)
            ? $" \"{Path.GetFullPath(Environment.GetCommandLineArgs()[0])}\"" : "";
        // Only local executable paths and a generated session ID appear on the command line.
        string arguments = $"\"{exe}\"{entry} {Argument} {id}\0";
        StartupInfo startup = new() { Size = Marshal.SizeOf<StartupInfo>() };
        if (!CreateProcessW(exe, arguments.ToCharArray(), 0, 0, false, CreateNoWindow, 0,
            AppContext.BaseDirectory, ref startup, out var info))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        try
        {
            return Process.GetProcessById(info.Pid);
        }
        finally
        {
            CloseHandle(info.Thread);
            CloseHandle(info.Process);
        }
    }
}

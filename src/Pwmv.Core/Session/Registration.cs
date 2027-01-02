using System.Diagnostics;
using System.Text.Json;

namespace Pwmv.Core.Session;

internal sealed record Registration(int Version, string Session, string Pipe, int Pid, long StartTime)
{
    private static string DirectoryPath => Path.Combine(
        Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "pwmv", "sessions");

    internal static string NewId() => $"mv_{Guid.NewGuid():N}";
    internal static bool ValidId(string id) =>
        id.StartsWith("mv_", StringComparison.Ordinal) && id.Length == 35 &&
        id.AsSpan(3).IndexOfAnyExcept("0123456789abcdef") < 0;

    internal static string PipeName(string id) => "pwmv-" + id;
    private static string FileName(string id) => Path.Combine(DirectoryPath, id + ".json");

    internal static IEnumerable<string> Sessions()
    {
        if (!Directory.Exists(DirectoryPath)) yield break;
        foreach (string file in Directory.EnumerateFiles(DirectoryPath, "mv_*.json"))
        {
            string id = Path.GetFileNameWithoutExtension(file);
            if (ValidId(id)) yield return id;
        }
    }

    internal static Registration ForProcess(string id, Process process) =>
        new(Protocol.Version, id, PipeName(id), process.Id, process.StartTime.ToUniversalTime().Ticks);

    internal static Registration? Read(string id)
    {
        if (!ValidId(id)) return null;
        try
        {
            using var input = new FileStream(FileName(id), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            if (input.Length > 4096) throw new InvalidDataException("Invalid registration length.");
            return JsonSerializer.Deserialize(input, WireJson.Default.Registration)
                ?? throw new InvalidDataException("Empty session registration.");
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    // A denied process query is inconclusive. Only a missing process or a
    // different identity proves that this registration is stale.
    internal bool? IsCurrent(string id)
    {
        if (Version != Protocol.Version || Session != id || Pipe != PipeName(id) || Pid <= 0) return false;
        try
        {
            using var process = Process.GetProcessById(Pid);
            return !process.HasExited && ForProcess(id, process) == this;
        }
        catch (ArgumentException) { return false; }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    internal void Register()
    {
        Directory.CreateDirectory(DirectoryPath);
        string temporary = FileName(Session) + ".tmp";
        try
        {
            File.WriteAllBytes(temporary, JsonSerializer.SerializeToUtf8Bytes(this, WireJson.Default.Registration));
            File.Move(temporary, FileName(Session));
        }
        finally { File.Delete(temporary); }
    }

    internal static void Remove(string id)
    {
        if (!ValidId(id)) return;
        try { File.Delete(FileName(id)); }
        catch (DirectoryNotFoundException) { }
    }
}

using System.Buffers.Binary;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Win32.SafeHandles;
using Pwmv.Core.Commands;

namespace Pwmv.Core.Session;

internal sealed record Request(int Version, Guid RequestId, Command Command);
internal sealed record Response(int Version, Guid RequestId, Reply Result);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(Registration))]
[JsonSerializable(typeof(Request))]
[JsonSerializable(typeof(Response))]
internal sealed partial class WireJson : JsonSerializerContext;

internal static class Protocol
{
    internal const int Version = 1;
    internal const string Worker = "--session-worker";
    internal const int StartupMs = 15000;
    internal const int ConnectMs = 2000;
    internal const int MaxRequest = 4 * 1024 * 1024;
    internal const int MaxResponse = 128 * 1024 * 1024;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out int processId);

    internal static int ServerPid(NamedPipeClientStream pipe) =>
        GetNamedPipeServerProcessId(pipe.SafePipeHandle, out int server)
            ? server : throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool WaitNamedPipeW(string name, uint timeout);

    // ConnectAsync times out for both busy and missing pipes. Only ERROR_FILE_NOT_FOUND
    // confirms that no server instance remains after the connection deadline.
    internal static bool PipeMissing(string name) =>
        !WaitNamedPipeW(@"\\.\pipe\" + name, 1) && Marshal.GetLastWin32Error() == 2;

    internal static async Task Write(Stream stream, byte[] payload, CancellationToken token)
    {
        byte[] length = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(length, payload.Length);
        await stream.WriteAsync(length, token);
        await stream.WriteAsync(payload, token);
    }

    internal static async Task<byte[]> Read(Stream stream, int maximum, CancellationToken token)
    {
        byte[] header = new byte[4];
        await stream.ReadExactlyAsync(header, token);
        int size = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (size <= 0 || size > maximum) throw new InvalidDataException("Invalid message length.");
        byte[] buffer = new byte[size];
        await stream.ReadExactlyAsync(buffer, token);
        return buffer;
    }

    internal static bool TransportFailure(Exception ex) =>
        ex is IOException or InvalidDataException or TimeoutException or OperationCanceledException or
            UnauthorizedAccessException or JsonException or ObjectDisposedException;
}

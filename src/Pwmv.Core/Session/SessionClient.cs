using System.Diagnostics;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text.Json;
using System.Text.Json.Nodes;
using Pwmv.Core.Commands;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Session;

internal sealed class SessionClient(Func<string, Process> launch)
{
    internal async Task<Reply> Run(Command command, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (command.Name != "list") return await Send(command, token);
        var ids = Registration.Sessions().Order().ToArray();
        JsonArray sessions = [];
        foreach (var group in ids.Chunk(16))
        {
            token.ThrowIfCancellationRequested();
            var replies = await Task.WhenAll(group.Select(id => Send(command with { Session = id }, token)));
            foreach (var reply in replies)
                if (reply.ExitCode == 0 && reply.Data["session"] != null) sessions.Add(reply.Data);
        }
        token.ThrowIfCancellationRequested();
        return new(0, sessions);
    }

    private async Task<Reply> Send(Command command, CancellationToken token)
    {
        bool open = command.Name == "open";
        string id = open ? Registration.NewId() : command.Session!;
        var request = new Request(Protocol.Version, Guid.NewGuid(), command with { Session = id });
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(request, WireJson.Default.Request);
        if (bytes.Length > Protocol.MaxRequest) throw Check.Invalid(command.Name, "Request exceeds 4 MiB.");
        Registration? endpoint = null;
        bool connected = false;
        bool stale = false;
        try
        {
            if (open)
            {
                using var worker = launch(id);
                endpoint = Registration.ForProcess(id, worker);
            }
            else endpoint = Registration.Read(id);
            if (endpoint == null)
                return Reply.Error(new("session_not_found", $"Session '{id}' was not found."), command.Name, id);
            bool? current = endpoint.IsCurrent(id);
            if (current != true)
            {
                stale = current == false;
                throw new IOException(stale ? "Stale session registration." : "Cannot verify the session process.");
            }

            using var pipe = new NamedPipeClientStream(".", endpoint.Pipe, PipeDirection.InOut,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly, TokenImpersonationLevel.Identification);
            await pipe.ConnectAsync(open ? Protocol.StartupMs : Protocol.ConnectMs);
            if (Protocol.ServerPid(pipe) != endpoint.Pid)
            {
                stale = true;
                throw new InvalidDataException("Session process mismatch.");
            }
            connected = true;
            using var timeout = new CancellationTokenSource(Protocol.StartupMs);
            await Protocol.Write(pipe, bytes, timeout.Token);

            using var waiting = new CancellationTokenSource();
            if (command.Name == "list") waiting.CancelAfter(Protocol.ConnectMs);
            var result = Protocol.Read(pipe, Protocol.MaxResponse, waiting.Token);
            if (token.CanBeCanceled && command.Name != "list")
            {
                var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                using var registration = token.Register(() => cancelled.TrySetResult());
                if (await Task.WhenAny(result, cancelled.Task) != result)
                {
                    var cancel = request with { Command = new("cancel", id) };
                    using var sending = new CancellationTokenSource(Protocol.ConnectMs);
                    try
                    {
                        await Protocol.Write(pipe, JsonSerializer.SerializeToUtf8Bytes(cancel, WireJson.Default.Request), sending.Token);
                    }
                    catch (Exception ex) when (Protocol.TransportFailure(ex)) { }
                }
            }

            var response = JsonSerializer.Deserialize(await result, WireJson.Default.Response);
            if (response is not { Version: Protocol.Version, Result: { } reply } || response.RequestId != request.RequestId)
                throw new InvalidDataException("Invalid session response.");
            return reply;
        }
        catch (Exception ex) when (Protocol.TransportFailure(ex) || ex is System.ComponentModel.Win32Exception or ArgumentException)
        {
            if (!open)
            {
                // A failed read can be a Windows sharing violation even when deletion
                // is permitted. Never unlink the only route to a live worker on that basis.
                stale |= endpoint == null
                    ? ex is InvalidDataException or JsonException
                    : endpoint.IsCurrent(id) == false ||
                        (!connected && ex is TimeoutException && Protocol.PipeMissing(endpoint.Pipe));
                if (stale)
                {
                    try { Registration.Remove(id); }
                    catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
                    {
                        // Leave it for a later probe. Other entries must still be listed.
                    }
                }
            }
            string message = connected
                ? $"Connection lost. Outcome unknown. Check {(open ? "list" : "state")} before retrying. {ex.Message}"
                : $"Cannot reach the session worker. {ex.Message}";
            string stage = connected ? "response" : !open && endpoint == null ? "registration" : "connect";
            string code = open || connected || stale ? "session_lost" : "session_unavailable";
            return Reply.Error(new(code, message, Stage: stage),
                command.Name, command.Session);
        }
    }
}

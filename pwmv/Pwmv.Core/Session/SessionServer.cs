using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Pipes;
using System.Text.Json;
using System.Text.Json.Nodes;
using Pwmv.Core.Commands;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Session;

internal sealed class SessionServer(string id, Func<ViewerServices> create)
{
    private readonly BlockingCollection<Job> queue = new();
    private volatile JsonObject? summary;
    private volatile bool busy;
    private long revision;

    // One thread owns all model and render operations. Each pipe independently
    // receives a second, correlated frame if its client asks to cancel.
    private sealed class Job(Command command)
    {
        private int started;
        internal readonly CancellationTokenSource Cancellation = new();
        internal readonly TaskCompletionSource<Reply> Done = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal Command Command => command;
        internal bool Start() => Interlocked.CompareExchange(ref started, 1, 0) == 0;

        internal void Cancel(long revision)
        {
            if (Start())
                Done.TrySetResult(Reply.Error(Check.Cancelled, command.Name, revision == 0 ? null : command.Session,
                    revision == 0 ? null : revision));
            else
                Cancellation.Cancel();
        }
    }

    internal int Run()
    {
        using var viewer = new Viewer(id);
        using var stopping = new CancellationTokenSource();
        var listener = Listen(stopping.Token);
        bool registered = false;
        int idleSeconds = 0;
        DateTimeOffset? deadline = DateTimeOffset.UtcNow.AddMilliseconds(Protocol.StartupMs);
        try
        {
            while (!viewer.Closed)
            {
                double remaining = deadline.HasValue ? (deadline.Value - DateTimeOffset.UtcNow).TotalMilliseconds : int.MaxValue;
                int wait = (int)Math.Clamp(Math.Ceiling(remaining), 0, int.MaxValue);
                if (!queue.TryTake(out var job, wait))
                {
                    if (queue.IsCompleted || deadline <= DateTimeOffset.UtcNow) break;
                    continue;
                }
                var command = job.Command;
                bool opening = command.Name == "open";
                if (!job.Start())
                {
                    if (opening && viewer.Revision == 0) break;
                    continue;
                }
                if (opening != (viewer.Revision == 0))
                {
                    job.Done.SetResult(Unavailable(command));
                    continue;
                }

                busy = true;
                try
                {
                    if (opening)
                    {
                        // Reserve the registration before publishing any output. Probes
                        // only see a summary once the initial snapshot has committed.
                        using var process = Process.GetCurrentProcess();
                        Registration.ForProcess(id, process).Register();
                        registered = true;
                        idleSeconds = command.IdleTimeout;
                    }
                    var result = viewer.Execute(command, create, job.Cancellation.Token);
                    if (viewer.Closed || opening && result.ExitCode != 0)
                    {
                        summary = null;
                        Registration.Remove(id);
                        registered = false;
                        viewer.Dispose();
                    }
                    else if (result.ExitCode == 0)
                    {
                        deadline = idleSeconds == 0 ? null : DateTimeOffset.UtcNow.AddSeconds(idleSeconds);
                        Interlocked.Exchange(ref revision, viewer.Revision);
                        summary = viewer.Summary(deadline);
                    }
                    job.Done.SetResult(result);
                }
                catch (Exception ex)
                {
                    job.Done.TrySetResult(Reply.Error(new("session_lost", ex.Message, Stage: "session"), command.Name,
                        command.Session, viewer.Revision == 0 ? null : viewer.Revision));
                    break;
                }
                finally { busy = false; }
            }
        }
        finally
        {
            summary = null;
            queue.CompleteAdding();
            stopping.Cancel();
            while (queue.TryTake(out var pending)) pending.Done.TrySetResult(Unavailable(pending.Command));
            try { if (registered) Registration.Remove(id); }
            finally
            {
                listener.GetAwaiter().GetResult();
                queue.Dispose();
            }
        }
        return 0;
    }

    private static Reply Unavailable(Command command) =>
        Reply.Error(new("session_not_found", "Session is not active."), command.Name, command.Session);

    private async Task Listen(CancellationToken stopping)
    {
        List<Task> clients = [];
        try
        {
            while (!stopping.IsCancellationRequested)
            {
                var pipe = new NamedPipeServerStream(Registration.PipeName(id), PipeDirection.InOut,
                    NamedPipeServerStream.MaxAllowedServerInstances, PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                try { await pipe.WaitForConnectionAsync(stopping); }
                catch { pipe.Dispose(); throw; }
                clients.RemoveAll(t => t.IsCompleted);
                clients.Add(Serve(pipe, stopping));
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested) { }
        finally
        {
            queue.CompleteAdding();
            await Task.WhenAll(clients);
        }
    }

    private async Task Serve(NamedPipeServerStream pipe, CancellationToken stopping)
    {
        using (pipe)
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stopping);
            timeout.CancelAfter(Protocol.StartupMs);
            var bytes = await Protocol.Read(pipe, Protocol.MaxRequest, timeout.Token);
            var request = JsonSerializer.Deserialize(bytes, WireJson.Default.Request);
            if (request is not { Version: Protocol.Version, Command: { } command } || command.Session != id) return;
            Reply reply;
            if (command.Name == "list")
            {
                var report = summary?.DeepClone() ?? new JsonObject();
                if (busy) report["status"] = "busy";
                reply = new(0, report);
            }
            else
            {
                var job = new Job(command);
                using var monitor = new CancellationTokenSource();
                using (job.Cancellation)
                {
                    try { queue.Add(job); }
                    catch (InvalidOperationException) { job.Done.SetResult(Unavailable(command)); }
                    var watch = WatchCancellation(pipe, request.RequestId, job, monitor.Token);
                    reply = await job.Done.Task;
                    monitor.Cancel();
                    await watch;
                }
            }

            var response = new Response(Protocol.Version, request.RequestId, reply);
            using var sending = new CancellationTokenSource(Protocol.StartupMs);
            await Protocol.Write(pipe, JsonSerializer.SerializeToUtf8Bytes(response, WireJson.Default.Response), sending.Token);
        }
        catch (Exception ex) when (Protocol.TransportFailure(ex))
        {
            // A disconnected client cannot acknowledge the outcome. Never retry its command.
        }
    }

    private async Task WatchCancellation(Stream pipe, Guid requestId, Job job, CancellationToken token)
    {
        try
        {
            var bytes = await Protocol.Read(pipe, 4096, token);
            var cancel = JsonSerializer.Deserialize(bytes, WireJson.Default.Request);
            if (cancel is { Version: Protocol.Version, Command.Name: "cancel" } &&
                cancel.RequestId == requestId && cancel.Command.Session == id)
                job.Cancel(Interlocked.Read(ref revision));
        }
        catch (Exception ex) when (Protocol.TransportFailure(ex)) { }
    }
}

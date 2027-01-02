using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Pwmv.Core.Commands;
using Pwmv.Core.Contracts;
using Pwmv.Core.Session;

namespace Pwmv.Cli;

internal static class CommandHost
{
    internal static int Run(string[] args, Func<ViewerServices> create, CancellationToken cancellation)
    {
        if (args is [WorkerProcess.Argument, var id] && Registration.ValidId(id))
            return new SessionServer(id, create).Run();

        Console.OutputEncoding = new UTF8Encoding(false);
        string name = args.FirstOrDefault() ?? "help";
        string? session = null;
        int index = Array.FindIndex(args, a => a is "--session" or "-s");
        if (index >= 0 && args.ElementAtOrDefault(index + 1) is string value && !value.StartsWith('-'))
            session = value;
        Reply result;
        try
        {
            if (Help.Show(args)) return 0;
            var command = Arguments.Parse(args, cancellation);
            session = command.Session;
            result = new SessionClient(WorkerProcess.Launch).Run(command, cancellation).GetAwaiter().GetResult();
        }
        catch (ViewerException ex) { result = Reply.Error(ex.Error, name, session); }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            result = Reply.Error(Check.Cancelled, name, session);
        }
        catch (Exception ex)
        {
            result = Reply.Error(new("session_lost", ex.Message, Stage: "client"), name, session);
        }

        if (args.Contains("--json")) Console.WriteLine(result.Data.ToJsonString());
        else if (result.ExitCode != 0)
        {
            var error = result.Data;
            string stage = error["stage"] == null ? "" : $" ({error["stage"]})";
            Console.Error.WriteLine($"pwmv {name} [{error["code"]}]{stage} {error["error"]} {error["path"]}".TrimEnd());
        }
        else if (result.Data is JsonArray list)
        {
            foreach (var item in list) Print(item!);
        }
        else Print(result.Data);
        return result.ExitCode;
    }

    private static void Print(JsonNode data)
    {
        Console.Write($"Session {data["session"]}  revision {data["revision"]}");
        if (data["frame"] != null) Console.Write($"  sequence {data["sequence"]}  frame {data["frame"]}");
        if (data["closed"] != null) Console.Write("  closed");
        if (data["status"] != null)
            Console.Write($"  {data["status"]}  {data["model"]}  {data["profile"]}  {data["backend"]}  {data["idleDeadline"]}");
        Console.WriteLine();
        if (data["image"] is JsonNode image) Console.WriteLine(image["path"]);
        if (data["command"]?.ToString() is "state" or "inspect" or "capabilities" or "sheet")
            Console.WriteLine(data.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        if (data["warnings"] is JsonArray warnings)
            foreach (var w in warnings) Console.Error.WriteLine($"[{w!["code"]}] {w["message"]} {w["path"]}".TrimEnd());
    }
}

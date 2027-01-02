using System.Reflection;
using System.Runtime.CompilerServices;
using Pwmv.Core.Contracts;

namespace Pwmv.Tests.Cli;

// The test SDK supplies an empty Main. Only when launched directly as a test executable
// does this assembly also act as the viewer host. A foreground thread runs after module
// initialization so an async pipe server can load other types from this assembly.
internal static class TestHost
{
    internal const string Home = "PWMV_AT_SANDBOX";
    internal const string Cancel = "PWMV_AT_CANCEL_FILE";
    internal const string Warp = "PWMV_AT_WARP";
    internal const string Consumer = "PWMV_AT_CONSUMER";

    [ModuleInitializer]
    internal static void Start()
    {
        if (Assembly.GetEntryAssembly() != typeof(TestHost).Assembly ||
            Environment.GetEnvironmentVariable(Home) is not string root) return;
        new Thread(() => Run(root)).Start();
    }

    private static void Run(string root)
    {
        try
        {
            var args = Environment.GetCommandLineArgs()[1..];
            // This entry point has no worker dispatch. Children inherit the same restriction.
            if (Environment.GetEnvironmentVariable(Consumer) == "1")
            {
                if (args.Length != 4) throw new ArgumentException("Expected model, output, profile and game directory.");
                var state = Pwmv.Consumer.Preview.Render(args[0], args[1],
                    args[2].Length == 0 ? null : args[2], args[3].Length == 0 ? null : args[3]);
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(state));
                return;
            }
            using var cancel = new CancellationTokenSource();
            string? signal = Environment.GetEnvironmentVariable(Cancel);
            Environment.SetEnvironmentVariable(Cancel, null); // a client signal must not kill the worker
            using var watcher = new Timer(_ =>
            {
                // No PID lookup or tree kill. Only processes started in this sandbox self-terminate.
                if (!File.Exists(Path.Combine(root, "running")) || File.Exists(Path.Combine(root, "stop-" + Environment.ProcessId)))
                    Environment.Exit(97);
                if (signal != null && File.Exists(signal + ".disconnect")) Environment.Exit(98);
                if (signal != null && File.Exists(signal) && !cancel.IsCancellationRequested)
                    cancel.Cancel();
            }, null, 0, 20);
            var method = Assembly.Load("pwmv").GetType("Pwmv.Cli.CommandHost")?.GetMethod("Run",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public,
                [typeof(string[]), typeof(Func<ViewerServices>), typeof(CancellationToken)])
                ?? throw new MissingMethodException("pwmv.dll is missing Pwmv.Cli.CommandHost.Run(string[], Func<ViewerServices>, CancellationToken)");
            ViewerServices Create() => new(new MeshLoader(root), () =>
                Environment.GetEnvironmentVariable(Warp) == "1" ? WarpRenderer() : new RecordingRenderer(root));
            Environment.ExitCode = method.CreateDelegate<Func<string[], Func<ViewerServices>, CancellationToken, int>>()
                (args, Create, cancel.Token);

            // Simulate a live process that has already torn down its pipe endpoint.
            string linger = Path.Combine(root, "linger-" + Environment.ProcessId);
            if (File.Exists(linger))
            {
                File.WriteAllText(Path.Combine(root, "endpoint-ended"), "");
                while (File.Exists(linger)) Thread.Sleep(20);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            Environment.ExitCode = 96;
        }
    }

    private static IRenderer WarpRenderer()
    {
        var type = typeof(IRenderer).Assembly.GetType("Pwmv.Core.Rendering.SceneRenderer", throwOnError: true)!;
        return (IRenderer)Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.Public |
            BindingFlags.NonPublic, null, [true], null)!;
    }
}

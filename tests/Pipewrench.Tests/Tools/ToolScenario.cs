using System.Text.Json;

namespace Pipewrench.Tests.Tools;

public abstract class ToolScenario : IDisposable
{
    protected readonly PipewrenchCli Cli = new();
    protected string Game => Path.Combine(Cli.Root, "My Game");
    protected string Steam => Path.Combine(Cli.Root, "Steam");
    protected string Config => Path.Combine(Cli.Root, ".config", "pipewrench", "profiles.toml");

    protected ToolScenario()
    {
        Directory.CreateDirectory(Path.Combine(Game, "bin"));
        Directory.CreateDirectory(Path.Combine(Steam, "steamapps"));
        Cli.Environment["SteamPath"] = Steam;
    }

    protected static Result Success(Result result)
    {
        Assert.True(result.ExitCode == 0, $"Exit {result.ExitCode}: {result.Stderr}\n{result.Stdout}");
        return result;
    }

    protected static void Failure(Result result, string hint)
    {
        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains(hint, result.Stderr, StringComparison.OrdinalIgnoreCase);
    }

    protected JsonElement Json(params string[] args) =>
        Success(Cli.Run([.. args, "--json"])).Json;

    protected JsonElement Write(object value, params string[] args)
    {
        var result = Success(Cli.RunWithInput(JsonSerializer.Serialize(value), [.. args, "--from-json", "--json"]));
        Assert.Equal(JsonValueKind.Object, result.Json.ValueKind);
        return result.Json;
    }

    protected void Create(string id = "mod") =>
        Write(new { id, name = "My Mod", engine = "source", installDir = Game }, "profile", "create");

    protected JsonElement Show(string id = "mod") => Json("profile", "show", id);

    protected JsonElement Preview(string tool, string id = "mod") =>
        Json("run", tool, "-p", id, "--dry-run");

    protected string Detectable(string name)
    {
        var path = Path.Combine(Game, "bin", name + ".exe");
        File.WriteAllText(path, "");
        return path;
    }

    public void Dispose() => Cli.Dispose();
}

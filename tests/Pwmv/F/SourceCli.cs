using System.Text.Json;
using Pipewrench.Tests.Pwmv.A;
using Pipewrench.Tests.Pwmv.D;

namespace Pipewrench.Tests.Pwmv.F;

// Real pwmv.dll, with an isolated home, profile, content tree and session registry.
internal sealed class SourceCli : IAsyncDisposable
{
    private readonly Sandbox box = new();
    private string? id;

    internal async Task<Result> Open(ModelSet files)
    {
        string game = box.DirectoryAt("install/content");
        string config = box.DirectoryAt(".config/pipewrench");
        File.WriteAllText(Path.Combine(config, "profiles.toml"), $"""
            [profiles.lab]
            id = "lab"
            template = "{files.Context.Template}"
            [profiles.lab.snapshot]
            name = "Panels"
            engine = "source"
            installDir = "{box.InRoot("install").Replace('\\', '/')}"
            """);
        File.WriteAllText(Path.Combine(game, "gameinfo.txt"),
            "GameInfo { FileSystem { SearchPaths { Game \"|gameinfo_path|.\" } } }");
        foreach (var file in files.Files.Values)
        {
            string path = Path.Combine(game, file.VirtualPath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var input = file.Open(default);
            using var output = File.Create(path);
            input.CopyTo(output);
        }

        var result = await box.Cli("open", "-p", "lab", "--game-dir", game, "-i", "game:" + files.Root.VirtualPath,
            "--idle-timeout", "60", "--json");
        if (result.ExitCode == 0) id = result.Json.GetProperty("session").GetString();
        return result;
    }

    internal Task<Result> Request(params string[] args) => box.Cli([.. args, "-s", id!, "--json"]);
    internal async Task<JsonElement> Ok(params string[] args) => (await Request(args)).Json();

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (id != null) await Ok("close");
        }
        finally { box.Dispose(); }
    }
}

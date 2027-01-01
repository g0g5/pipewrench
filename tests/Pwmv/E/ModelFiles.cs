using System.Text.Json;
using Pipewrench.Tests.Models;
using Pipewrench.Tests.Pwmv.A;
using Pwmv.Core;
using Pwmv.Core.Contracts;
using Pwmv.Core.Models;
using Pwmv.Core.Resources;

namespace Pipewrench.Tests.Pwmv.E;

// Only use Sandbox.Cli (pwmv.dll). Sandbox.Host would substitute the A test scene.
internal sealed class ModelFiles : IDisposable
{
    private readonly Sandbox box = new();
    private string? id;
    private string Path => box.InRoot("guard.mdl");

    internal ModelFiles(byte[] main, byte[]? textures = null, byte[]? group = null)
    {
        File.WriteAllBytes(Path, main);
        if (textures != null) File.WriteAllBytes(box.InRoot("guardT.mdl"), textures);
        if (group != null) File.WriteAllBytes(box.InRoot("guard01.mdl"), group);
    }

    internal static ModelFiles Guard(bool complete = true) => new(
        StudioFile.Gold("guard", null, separateSequence: true),
        complete ? StudioFile.Gold("guardT", "coat.bmp", textureOnly: true) : null,
        complete ? StudioFile.SequenceGroup("guard") : null);

    internal IScene Load() => ViewerComposition.Create().Loader.Load(new(Path), default);

    internal ModelDocument Read()
    {
        using var resources = new ResourceResolver().Open(new(Path), default);
        return new ModelReader().Read(resources.Root, resources, default);
    }

    internal async Task<JsonElement> Open()
    {
        var response = (await box.Cli("open", "-i", Path, "--idle-timeout", "60", "--json")).Json();
        id = response.GetProperty("session").GetString();
        return response;
    }

    internal Task<Result> Request(params string[] args) => box.Cli([.. args, "-s", id!, "--json"]);
    internal async Task<JsonElement> Ok(params string[] args) => (await Request(args)).Json();
    internal async Task Close() => await Ok("close");
    public void Dispose() => box.Dispose();
}

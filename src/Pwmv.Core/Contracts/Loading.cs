using Pipewrench.Assets.Studio;

namespace Pwmv.Core.Contracts;

internal sealed record Warning(string Code, string Message, int? Count = null, string? Path = null);

internal sealed record Failure(string Code, string Message, int ExitCode = 1,
    string? Field = null, string? Reason = null, string? Path = null,
    double? Min = null, double? Max = null, string? Stage = null);

internal sealed class ViewerException(Failure error) : Exception(error.Message)
{
    public Failure Error { get; } = error;
}

internal sealed record OpenRequest(string Input, string? Profile = null, string? GameDir = null);

internal sealed record Origin(string Path, string? Entry = null);

// Each Open returns a new seekable stream at offset zero. The caller owns the stream.
internal sealed record Resource(string VirtualPath, Origin Origin, Func<CancellationToken, Stream> Open);

internal sealed record GameContext(string? Profile, string? Template, string? Engine,
    string? InstallDir, string? GameDir, string? LocalRoot);

internal interface IResourceResolver
{
    IResourceSet Open(OpenRequest request, CancellationToken token);
}

internal interface IResourceSet : IDisposable
{
    GameContext Context { get; }
    Resource Root { get; }
    IReadOnlyList<Warning> Warnings { get; }
    Resource? Find(string virtualPath, CancellationToken token);
}

internal sealed record Dependency(string Path, Origin? Origin, string? Problem = null);

internal sealed record ModelInfo(OpenRequest Request, GameContext Context, Origin Origin,
    int Version, string Engine, string Backend, string Baseline,
    IReadOnlyList<Dependency> Dependencies, IReadOnlyList<Warning> Warnings);

// The loader owns one set of version-specific Studio data per read. Adapters only read it.
internal sealed record ModelDocument(ModelInfo Info, SourceMdlFileDataBase Mdl,
    SourceFileData? Vtx = null, SourceFileData? Vvd = null, SourceFileData? Ani = null,
    SourceFileData? Phy = null, SourceMdlFileDataBase? TextureMdl = null,
    IReadOnlyDictionary<int, SourceMdlFileDataBase>? SequenceGroups = null);

internal interface IModelReader
{
    ModelDocument Read(Resource model, IResourceSet resources, CancellationToken token);
}

internal interface IModelAdapter
{
    bool Supports(int version);

    // On success the scene owns resources. On failure the loader disposes them.
    IScene Create(ModelDocument model, IResourceSet resources, IModelReader reader,
        CancellationToken token);
}

internal interface ISceneLoader
{
    IScene Load(OpenRequest request, CancellationToken token);
}

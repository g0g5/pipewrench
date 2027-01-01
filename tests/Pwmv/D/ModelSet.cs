using System.Reflection;
using Pipewrench.Tests.Models;
using Pwmv.Core.Contracts;

namespace Pipewrench.Tests.Pwmv.D;

// Keep the tests executable on the contracts-only commit. All calls after construction
// go through the production interfaces, including reads of included models.
internal static class Entry
{
    private static T Construct<T>(string name, Type[] signature, params object[] args)
    {
        var type = typeof(IModelReader).Assembly.GetType("Pwmv.Core.Models." + name);
        Assert.True(type != null, $"Missing Pwmv.Core.Models.{name} in Pwmv.Core");
        var ctor = type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, signature, null);
        Assert.NotNull(ctor);
        return Assert.IsAssignableFrom<T>(ctor.Invoke(args));
    }

    internal static IModelReader Reader() => Construct<IModelReader>("ModelReader", []);

    internal static ISceneLoader Loader(IResourceResolver resolver, params IModelAdapter[] adapters) =>
        Construct<ISceneLoader>("SceneLoader", [typeof(IResourceResolver), typeof(IReadOnlyList<IModelAdapter>)],
            resolver, adapters);
}

// No file with these paths needs to exist. Every entry has an independent origin
// and opens as a fresh stream over a non-zero slice of a larger buffer.
internal sealed class ModelSet : IResourceResolver, IResourceSet
{
    internal const string Mug = "models/demo/mug.mdl";
    internal const string Vtx = "models/demo/mug.dx90.vtx";
    internal const string Vvd = "models/demo/mug.vvd";
    internal const string Ani = "models/demo/mug.ani";
    internal const string Guard = "models/demo/guard.mdl";
    internal const string Group = "models/demo/guard01.mdl";
    internal const string Texture = "models/demo/guardT.mdl";
    internal static GameContext SourceContext => new("lab", "sdk2013mp", "source", @"D:\game", @"D:\game\mod", null);
    internal static GameContext GoldContext => new("test", "hl", "goldsrc", @"D:\hl", @"D:\hl\valve", null);
    internal static GameContext LocalContext => new(null, null, null, null, null, @"D:\work");

    internal readonly Dictionary<string, Resource> Files = new(StringComparer.OrdinalIgnoreCase);
    internal readonly List<Stream> Streams = [];
    internal int Disposals { get; private set; }
    internal OpenRequest? Request { get; private set; }
    public GameContext Context { get; set; }
    public Resource Root { get; }
    public IReadOnlyList<Warning> Warnings { get; set; } = [];

    internal ModelSet(string path, byte[] bytes, GameContext context, string? local = null)
    {
        Context = context;
        Root = Add(path, bytes, local is null ? null : new Origin(local));
    }

    internal static ModelSet Source(byte[]? mdl = null, string? local = null)
    {
        var set = new ModelSet(Mug, mdl ?? StudioFile.Source("mug", version: 48), SourceContext, local);
        set.Add(Vvd, StudioFile.Vvd());
        set.Add(Vtx, StudioFile.Vtx());
        return set;
    }

    internal Resource Add(string path, byte[] bytes, Origin? origin = null)
    {
        var buffer = new byte[bytes.Length + 16];
        bytes.CopyTo(buffer, 8);
        return Files[path] = new Resource(path, origin ?? new Origin(@"D:\mounted\lab_dir.vpk", path), token =>
        {
            token.ThrowIfCancellationRequested();
            Assert.Equal(0, Disposals);
            var stream = new MemoryStream(buffer, 8, bytes.Length, writable: false);
            Streams.Add(stream);
            return stream;
        });
    }

    public IResourceSet Open(OpenRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        Assert.Null(Request);
        Request = request;
        return this;
    }

    public Resource? Find(string virtualPath, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        Assert.Equal(0, Disposals);
        return Files.GetValueOrDefault(virtualPath.Replace('\\', '/'));
    }

    internal void AssertClosed()
    {
        Assert.NotEmpty(Streams);
        Assert.All(Streams, stream => Assert.False(stream.CanRead));
    }

    public void Dispose() => Disposals++;
}

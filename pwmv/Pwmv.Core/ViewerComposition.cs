using Pwmv.Core.Contracts;

namespace Pwmv.Core;

// Each subsystem provides its own registration beside the implementation.
// Create services in the session process so help and client commands never allocate a device.
internal static partial class ViewerComposition
{
    internal static ViewerServices Create()
    {
        IResourceResolver? resources = null;
        Func<IRenderer>? renderer = null;
        RegisterResources(ref resources);
        RegisterRenderer(ref renderer);
        if (resources is null) throw Unavailable("resource resolver");
        if (renderer is null) throw Unavailable("renderer");

        List<IModelAdapter> adapters = [];
        RegisterGoldSrc(adapters);
        RegisterSource(adapters);
        RegisterPreview(adapters);

        ISceneLoader? loader = null;
        RegisterLoader(resources, adapters, ref loader);
        return new ViewerServices(loader ?? throw Unavailable("model loader"), renderer);
    }

    private static ViewerException Unavailable(string component) =>
        new(new Failure("backend_unavailable", $"No {component} registered.", Stage: "open"));

    static partial void RegisterResources(ref IResourceResolver? resources);
    static partial void RegisterRenderer(ref Func<IRenderer>? renderer);
    static partial void RegisterLoader(IResourceResolver resources, IReadOnlyList<IModelAdapter> adapters,
        ref ISceneLoader? loader);
    static partial void RegisterGoldSrc(List<IModelAdapter> adapters);
    static partial void RegisterSource(List<IModelAdapter> adapters);
    static partial void RegisterPreview(List<IModelAdapter> adapters);
}

using Pwmv.Core.Contracts;

namespace Pwmv.Core;

internal static partial class ViewerComposition
{
    static partial void RegisterLoader(IResourceResolver resources, IReadOnlyList<IModelAdapter> adapters,
        ref ISceneLoader? loader) => loader = new Models.SceneLoader(resources, adapters);
}

using Pwmv.Core.Contracts;

namespace Pwmv.Core;

internal static partial class ViewerComposition
{
    static partial void RegisterResources(ref IResourceResolver? resources) =>
        resources = new Resources.ResourceResolver();
}

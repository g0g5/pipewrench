using Pwmv.Core.Contracts;
using Pwmv.Core.Rendering;

namespace Pwmv.Core;

internal static partial class ViewerComposition
{
    static partial void RegisterRenderer(ref Func<IRenderer>? renderer) =>
        renderer = static () => new SceneRenderer();
}

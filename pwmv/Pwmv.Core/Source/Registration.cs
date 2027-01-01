using Pwmv.Core.Contracts;
using Pwmv.Core.Source;

namespace Pwmv.Core;

internal static partial class ViewerComposition
{
    static partial void RegisterSource(List<IModelAdapter> adapters) => adapters.Add(new SourceAdapter());
}

using Pwmv.Core.Contracts;
using Pwmv.Core.GoldSrc;

namespace Pwmv.Core;

internal static partial class ViewerComposition
{
    static partial void RegisterGoldSrc(List<IModelAdapter> adapters) => adapters.Add(new GoldSrcAdapter());
}

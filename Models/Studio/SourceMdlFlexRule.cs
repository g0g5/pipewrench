#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlFlexRule
{
	public int flexIndex;

	public int opCount;

	public int opOffset;

	public List<SourceMdlFlexOp> theFlexOps;
}

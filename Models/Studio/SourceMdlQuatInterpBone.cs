#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlQuatInterpBone
{
	public int controlBoneIndex;

	public int triggerCount;

	public int triggerOffset;

	public List<SourceMdlQuatInterpBoneInfo> theTriggers;
}

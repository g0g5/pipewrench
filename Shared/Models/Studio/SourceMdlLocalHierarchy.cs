#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlLocalHierarchy
{
	public int boneIndex;

	public int boneNewParentIndex;

	public float startInfluence;

	public float peakInfluence;

	public float tailInfluence;

	public float endInfluence;

	public int startFrameIndex;

	public int localAnimOffset;

	public int[] unused;

	public List<SourceMdlCompressedIkError> theLocalAnims;

	public SourceMdlLocalHierarchy()
	{
		unused = new int[4];
	}
}

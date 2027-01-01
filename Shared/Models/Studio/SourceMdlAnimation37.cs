#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlAnimation37
{
	public int flags;

	public int[] animationValueOffsets;

	public int unused;

	public SourceVector position;

	public SourceQuaternion rotationQuat;

	public List<SourceMdlAnimationValue10>[] theAnimationValues;

	public const int STUDIO_POS_ANIMATED = 1;

	public const int STUDIO_ROT_ANIMATED = 2;

	public SourceMdlAnimation37()
	{
		animationValueOffsets = new int[6];
		theAnimationValues = new List<SourceMdlAnimationValue10>[6];
	}
}

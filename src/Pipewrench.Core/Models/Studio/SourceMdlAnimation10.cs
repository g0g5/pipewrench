#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlAnimation10
{
	public ushort[] animationValueOffsets;

	public List<SourceMdlAnimationValue10>[] theAnimationValues;

	public SourceMdlAnimation10()
	{
		animationValueOffsets = new ushort[6];
		theAnimationValues = new List<SourceMdlAnimationValue10>[6];
		checked
		{
			int num = animationValueOffsets.Length - 1;
			for (int offsetIndex = 0; offsetIndex <= num; offsetIndex++)
			{
				theAnimationValues[offsetIndex] = new List<SourceMdlAnimationValue10>();
			}
		}
	}
}

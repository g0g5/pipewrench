#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlAnimation2531
{
	public double unknown;

	public int[] theOffsets;

	public List<SourceMdlAnimationValue2531> thePositionAnimationXValues;

	public List<SourceMdlAnimationValue2531> thePositionAnimationYValues;

	public List<SourceMdlAnimationValue2531> thePositionAnimationZValues;

	public List<SourceMdlAnimationValue2531> theRotationAnimationXValues;

	public List<SourceMdlAnimationValue2531> theRotationAnimationYValues;

	public List<SourceMdlAnimationValue2531> theRotationAnimationZValues;

	public List<SourceMdlAnimationValue2531> theRotationAnimationWValues;

	public const int STUDIO_POS_ANIMATED = 1;

	public const int STUDIO_ROT_ANIMATED = 2;

	public SourceMdlAnimation2531()
	{
		theOffsets = new int[7];
		thePositionAnimationXValues = new List<SourceMdlAnimationValue2531>();
		thePositionAnimationYValues = new List<SourceMdlAnimationValue2531>();
		thePositionAnimationZValues = new List<SourceMdlAnimationValue2531>();
		theRotationAnimationXValues = new List<SourceMdlAnimationValue2531>();
		theRotationAnimationYValues = new List<SourceMdlAnimationValue2531>();
		theRotationAnimationZValues = new List<SourceMdlAnimationValue2531>();
		theRotationAnimationWValues = new List<SourceMdlAnimationValue2531>();
	}
}

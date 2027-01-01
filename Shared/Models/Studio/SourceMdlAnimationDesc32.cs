#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlAnimationDesc32 : SourceMdlAnimationDescBase
{
	public int nameOffset;

	public double fps;

	public int flags;

	public int frameCount;

	public int movementCount;

	public int movementOffset;

	public SourceVector bbMin;

	public SourceVector bbMax;

	public int animOffset;

	public int ikRuleCount;

	public int ikRuleOffset;

	public int[] unused;

	public List<SourceMdlAnimation37> theAnimations;

	public List<SourceMdlIkRule37> theIkRules;

	public List<SourceMdlMovement> theMovements;

	public bool theAnimIsLinkedToSequence;

	public List<SourceMdlSequenceDesc32> theLinkedSequences;

	public SourceMdlAnimationDesc32()
	{
		bbMin = new SourceVector();
		bbMax = new SourceVector();
		unused = new int[8];
		theAnimIsLinkedToSequence = false;
		theLinkedSequences = new List<SourceMdlSequenceDesc32>();
	}
}

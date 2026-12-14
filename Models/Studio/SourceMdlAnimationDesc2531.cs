#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlAnimationDesc2531 : SourceMdlAnimationDescBase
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

	public List<SourceMdlAnimation2531> theAnimations;

	public SourceMdlAnimationDesc2531()
	{
		bbMin = new SourceVector();
		bbMax = new SourceVector();
		unused = new int[3];
	}
}

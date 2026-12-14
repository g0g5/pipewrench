#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlAnimationDesc31 : SourceMdlAnimationDescBase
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

	public List<SourceMdlAnimation31> theAnimations;

	public List<SourceMdlMovement> theMovements;

	public SourceMdlAnimationDesc31()
	{
		bbMin = new SourceVector();
		bbMax = new SourceVector();
	}
}

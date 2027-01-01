#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlSequenceDesc06
{
	public char[] name;

	public double fps;

	public int flags;

	public int eventCount;

	public int eventOffset;

	public int frameCount;

	public int unused01;

	public int pivotCount;

	public int pivotOffset;

	public int motiontype;

	public int motionbone;

	public int unused02;

	public SourceVector linearmovement;

	public int blendCount;

	public int animOffset;

	public int[] unused03;

	public string theName;

	public string theSmdRelativePathFileName;

	public List<SourceMdlAnimation06> theAnimations;

	public List<SourceMdlEvent06> theEvents;

	public List<SourceMdlPivot06> thePivots;

	public const int STUDIO_LOOPING = 1;

	public SourceMdlSequenceDesc06()
	{
		name = new char[32];
		linearmovement = new SourceVector();
		unused03 = new int[2];
	}
}

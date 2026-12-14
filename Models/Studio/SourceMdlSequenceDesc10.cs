#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlSequenceDesc10
{
	public char[] name;

	public double fps;

	public int flags;

	public int activityId;

	public int activityWeight;

	public int eventCount;

	public int eventOffset;

	public int frameCount;

	public int pivotCount;

	public int pivotOffset;

	public int motiontype;

	public int motionbone;

	public SourceVector linearmovement;

	public int automoveposindex;

	public int automoveangleindex;

	public SourceVector bbMin;

	public SourceVector bbMax;

	public int blendCount;

	public int animOffset;

	public int[] blendType;

	public double[] blendStart;

	public double[] blendEnd;

	public int blendParent;

	public int groupIndex;

	public int entryNodeIndex;

	public int exitNodeIndex;

	public int nodeFlags;

	public int nextSeq;

	public string theName;

	public List<string> theSmdRelativePathFileNames;

	public List<SourceMdlAnimation10> theAnimations;

	public List<SourceMdlEvent10> theEvents;

	public List<SourceMdlPivot10> thePivots;

	public const int STUDIO_LOOPING = 1;

	public SourceMdlSequenceDesc10()
	{
		name = new char[32];
		linearmovement = new SourceVector();
		bbMin = new SourceVector();
		bbMax = new SourceVector();
		blendType = new int[2];
		blendStart = new double[2];
		blendEnd = new double[2];
	}
}

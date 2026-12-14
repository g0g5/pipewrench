#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlSequenceDesc32 : SourceMdlSequenceDescBase
{
	public int nameOffset;

	public int activityNameOffset;

	public int flags;

	public int activity;

	public int activityWeight;

	public int eventCount;

	public int eventOffset;

	public SourceVector bbMin;

	public SourceVector bbMax;

	public int frameCount;

	public int animDescIndex;

	public int unknown;

	public int sequenceGroup;

	public int[] groupSize;

	public int[] paramIndex;

	public float[] paramStart;

	public float[] paramEnd;

	public int paramParent;

	public float fadeInTime;

	public float fadeOutTime;

	public int entryNodeIndex;

	public int exitNodeIndex;

	public int nodeFlags;

	public float entryPhase;

	public float exitPhase;

	public float lastFrame;

	public int nextSeq;

	public int pose;

	public int ikRuleCount;

	public int autoLayerCount;

	public int autoLayerOffset;

	public int weightOffset;

	public int poseKeyOffset;

	public int ikLockCount;

	public int ikLockOffset;

	public int keyValueOffset;

	public int keyValueSize;

	public int[] unused;

	public string theActivityName;

	public List<SourceMdlAutoLayer37> theAutoLayers;

	public List<double> theBoneWeights;

	public List<SourceMdlEvent37> theEvents;

	public List<SourceMdlIkLock37> theIkLocks;

	public string theKeyValues;

	public string theName;

	public List<double> thePoseKeys;

	public int theWeightListIndex;

	public bool theBoneWeightsAreDefault;

	public SourceMdlSequenceDesc32()
	{
		bbMin = new SourceVector();
		bbMax = new SourceVector();
		groupSize = new int[2];
		paramIndex = new int[2];
		paramStart = new float[2];
		paramEnd = new float[2];
		unused = new int[2];
	}
}

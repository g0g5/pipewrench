#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlSequenceDesc : SourceMdlSequenceDescBase
{
	public int baseHeaderOffset;

	public int nameOffset;

	public int activityNameOffset;

	public int flags;

	public int activity;

	public int activityWeight;

	public int eventCount;

	public int eventOffset;

	public SourceVector bbMin;

	public SourceVector bbMax;

	public int blendCount;

	public int animIndexOffset;

	public int movementIndex;

	public int[] groupSize;

	public int[] paramIndex;

	public float[] paramStart;

	public float[] paramEnd;

	public int paramParent;

	public float fadeInTime;

	public float fadeOutTime;

	public int localEntryNodeIndex;

	public int localExitNodeIndex;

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

	public int cyclePoseIndex;

	public int[] unused;

	public int activityModifierOffset;

	public int activityModifierCount;

	public int animTagOffset;

	public int animTagCount;

	public int rootDriverBoneIndex;

	public string theName;

	public string theActivityName;

	public List<double> thePoseKeys;

	public List<SourceMdlEvent> theEvents;

	public List<SourceMdlAutoLayer> theAutoLayers;

	public List<SourceMdlIkLock> theIkLocks;

	public List<double> theBoneWeights;

	public int theWeightListIndex;

	public List<short> theAnimDescIndexes;

	public string theKeyValues;

	public List<SourceMdlActivityModifier> theActivityModifiers;

	public List<SourceMdlAnimTag> theAnimTags;

	public bool theBoneWeightsAreDefault;

	public string theCorrectiveAnimationName;

	public SourceMdlSequenceDesc()
	{
		bbMin = new SourceVector();
		bbMax = new SourceVector();
		groupSize = new int[2];
		paramIndex = new int[2];
		paramStart = new float[2];
		paramEnd = new float[2];
		unused = new int[7];
		theWeightListIndex = -1;
		theCorrectiveAnimationName = null;
	}
}

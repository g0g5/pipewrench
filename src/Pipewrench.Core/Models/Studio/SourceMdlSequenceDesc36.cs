#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlSequenceDesc36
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

	public int blendCount;

	public List<List<short>> anim;

	public int movementIndex;

	public int[] groupSize;

	public int[] paramIndex;

	public float[] paramStart;

	public float[] paramEnd;

	public int paramParent;

	public int sequenceGroup;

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

	public List<short> theAnimDescIndexes;

	public List<SourceMdlAutoLayer37> theAutoLayers;

	public List<double> theBoneWeights;

	public List<SourceMdlEvent37> theEvents;

	public List<SourceMdlIkLock37> theIkLocks;

	public string theKeyValues;

	public string theName;

	public List<double> thePoseKeys;

	public int theWeightListIndex;

	public bool theBoneWeightsAreDefault;

	public SourceMdlSequenceDesc36()
	{
		bbMin = new SourceVector();
		bbMax = new SourceVector();
		groupSize = new int[2];
		paramIndex = new int[2];
		paramStart = new float[2];
		paramEnd = new float[2];
		unused = new int[3];
		anim = new List<List<short>>(SourceModule2531.MAXSTUDIOBLENDS);
		checked
		{
			int num = SourceModule2531.MAXSTUDIOBLENDS - 1;
			for (int rowIndex = 0; rowIndex <= num; rowIndex++)
			{
				List<short> animRow = new List<short>(SourceModule2531.MAXSTUDIOBLENDS);
				int num2 = SourceModule2531.MAXSTUDIOBLENDS - 1;
				for (int columnIndex = 0; columnIndex <= num2; columnIndex++)
				{
					animRow.Add(0);
				}
				anim.Add(animRow);
			}
		}
	}
}

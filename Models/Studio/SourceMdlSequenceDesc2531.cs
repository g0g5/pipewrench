#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlSequenceDesc2531 : SourceMdlSequenceDescBase
{
	public int nameOffset;

	public int activityNameOffset;

	public int flags;

	public int activityId;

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

	public double[] paramStart;

	public double[] paramEnd;

	public int paramParent;

	public int sequenceGroup;

	public double fadeInTime;

	public double fadeOutTime;

	public double test;

	public int localEntryNodeIndex;

	public int localExitNodeIndex;

	public int nodeFlags;

	public double entryPhase;

	public double exitPhase;

	public double lastFrame;

	public int nextSeq;

	public int pose;

	public int ikRuleCount;

	public int autoLayerCount;

	public int autoLayerOffset;

	public int unknown01;

	public double[] test02;

	public int test03;

	public int ikLockCount;

	public int ikLockOffset;

	public int keyValueSize;

	public int keyValueOffset;

	public double unknown02;

	public double unknown03;

	public int[] unknown04;

	public double[] unknown05;

	public string theName;

	public string theActivityName;

	public List<double> thePoseKeys;

	public List<SourceMdlEvent> theEvents;

	public List<SourceMdlAutoLayer> theAutoLayers;

	public List<SourceMdlIkLock> theIkLocks;

	public List<double> theBoneWeights;

	public int theWeightListIndex;

	public string theKeyValues;

	public bool theBoneWeightsAreDefault;

	public SourceMdlSequenceDesc2531()
	{
		bbMin = new SourceVector();
		bbMax = new SourceVector();
		groupSize = new int[2];
		paramIndex = new int[2];
		paramStart = new double[2];
		paramEnd = new double[2];
		test02 = new double[6];
		unknown04 = new int[7];
		unknown05 = new double[3];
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

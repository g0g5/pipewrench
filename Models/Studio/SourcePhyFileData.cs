#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourcePhyFileData : SourceFileData
{
	public int size;

	public int id;

	public int solidCount;

	public int checksum;

	public string thePhysicsMeshSmdFileName;

	public long theSourcePhyKeyValueDataOffset;

	public List<SourcePhyCollisionData> theSourcePhyCollisionDatas;

	public List<SourcePhyPhysCollisionModel> theSourcePhyPhysCollisionModels;

	public SortedList<int, SourcePhyRagdollConstraint> theSourcePhyRagdollConstraintDescs;

	public List<SourcePhyCollisionPair> theSourcePhyCollisionPairs;

	public bool theSourcePhySelfCollides;

	public SourcePhyAnimatedFrictionSection theSourcePhyAnimatedFrictionSection;

	public SourcePhyEditParamsSection theSourcePhyEditParamsSection;

	public SourcePhyPhysCollisionModel theSourcePhyPhysCollisionModelMostUsedValues;

	public string theSourcePhyCollisionText;

	public int theSourcePhyMaxConvexPieces;

	public SourcePhyFileData()
	{
		theSourcePhySelfCollides = true;
	}
}

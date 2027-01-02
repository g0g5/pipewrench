#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlFileData37 : SourceMdlFileDataBase
{
	public char[] name;

	public SourceVector eyePosition;

	public SourceVector illuminationPosition;

	public SourceVector hullMinPosition;

	public SourceVector hullMaxPosition;

	public SourceVector viewBoundingBoxMinPosition;

	public SourceVector viewBoundingBoxMaxPosition;

	public int flags;

	public int boneCount;

	public int boneOffset;

	public int boneControllerCount;

	public int boneControllerOffset;

	public int hitboxSetCount;

	public int hitboxSetOffset;

	public int animationCount;

	public int animationOffset;

	public int animationGroupCount;

	public int animationGroupOffset;

	public int boneDescCount;

	public int boneDescOffset;

	public int localSequenceCount;

	public int localSequenceOffset;

	public int sequencesIndexedFlag;

	public int sequenceGroupCount;

	public int sequenceGroupOffset;

	public int textureCount;

	public int textureOffset;

	public int texturePathCount;

	public int texturePathOffset;

	public int skinReferenceCount;

	public int skinFamilyCount;

	public int skinOffset;

	public int bodyPartCount;

	public int bodyPartOffset;

	public int localAttachmentCount;

	public int localAttachmentOffset;

	public int transitionCount;

	public int transitionOffset;

	public int flexDescCount;

	public int flexDescOffset;

	public int flexControllerCount;

	public int flexControllerOffset;

	public int flexRuleCount;

	public int flexRuleOffset;

	public int ikChainCount;

	public int ikChainOffset;

	public int mouthCount;

	public int mouthOffset;

	public int localPoseParamaterCount;

	public int localPoseParameterOffset;

	public int surfacePropOffset;

	public int keyValueOffset;

	public int keyValueSize;

	public int localIkAutoPlayLockCount;

	public int localIkAutoPlayLockOffset;

	public double mass;

	public int contents;

	public int[] unused;

	public List<SourceMdlAnimationDesc37> theAnimationDescs;

	public List<SourceMdlAnimGroup37> theAnimGroups;

	public List<SourceMdlAttachment37> theAttachments;

	public List<SourceMdlBodyPart37> theBodyParts;

	public List<SourceMdlBoneController37> theBoneControllers;

	public List<SourceMdlBoneDesc37> theBoneDescs;

	public List<SourceMdlBone37> theBones;

	public List<SourceMdlFlexController> theFlexControllers;

	public List<SourceMdlFlexDesc> theFlexDescs;

	public List<SourceMdlFlexRule> theFlexRules;

	public List<SourceMdlHitboxSet37> theHitboxSets;

	public List<SourceMdlIkChain37> theIkChains;

	public List<SourceMdlIkLock37> theIkLocks;

	public List<string> theIncludeModelFileNames;

	public string theKeyValuesText;

	public List<SourceMdlMouth> theMouths;

	public List<SourceMdlPoseParamDesc> thePoseParamDescs;

	public List<SourceMdlSequenceDesc37> theSequenceDescs;

	public List<SourceMdlSequenceGroup37> theSequenceGroups;

	public List<List<short>> theSkinFamilies;

	public string theSurfacePropName;

	public List<string> theTexturePaths;

	public List<SourceMdlTexture37> theTextures;

	public List<List<int>> theTransitions;

	public bool theModelCommandIsUsed;

	public bool theProceduralBonesCommandIsUsed;

	public SortedList<string, int> theBoneNameToBoneIndexMap;

	public List<int> theEyelidFlexFrameIndexes;

	public SourceMdlAnimationDesc37 theFirstAnimationDesc;

	public SortedList<int, AnimationFrameLine> theFirstAnimationDescFrameLines;

	public List<FlexFrame37> theFlexFrames;

	public List<SourceMdlVertex37> theVertexes;

	public List<SourceMdlWeightList> theWeightLists;

	public SourceMdlFileData37()
	{
		name = new char[64];
		eyePosition = new SourceVector();
		illuminationPosition = new SourceVector();
		hullMinPosition = new SourceVector();
		hullMaxPosition = new SourceVector();
		viewBoundingBoxMinPosition = new SourceVector();
		viewBoundingBoxMaxPosition = new SourceVector();
		unused = new int[9];
		theBoneNameToBoneIndexMap = new SortedList<string, int>();
		theFirstAnimationDescFrameLines = new SortedList<int, AnimationFrameLine>();
		theWeightLists = new List<SourceMdlWeightList>();
		theModelCommandIsUsed = false;
		theProceduralBonesCommandIsUsed = false;
	}
}

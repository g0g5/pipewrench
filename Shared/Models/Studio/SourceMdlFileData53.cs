#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlFileData53 : SourceMdlFileDataBase
{
	public int nameCopyOffset;

	public char[] name;

	public float eyePositionX;

	public float eyePositionY;

	public float eyePositionZ;

	public SourceVector illuminationPosition;

	public float hullMinPositionX;

	public float hullMinPositionY;

	public float hullMinPositionZ;

	public float hullMaxPositionX;

	public float hullMaxPositionY;

	public float hullMaxPositionZ;

	public float viewBoundingBoxMinPositionX;

	public float viewBoundingBoxMinPositionY;

	public float viewBoundingBoxMinPositionZ;

	public float viewBoundingBoxMaxPositionX;

	public float viewBoundingBoxMaxPositionY;

	public float viewBoundingBoxMaxPositionZ;

	public int flags;

	public int boneCount;

	public int boneOffset;

	public int boneControllerCount;

	public int boneControllerOffset;

	public int hitboxSetCount;

	public int hitboxSetOffset;

	public int localAnimationCount;

	public int localAnimationOffset;

	public int localSequenceCount;

	public int localSequenceOffset;

	public int activityListVersion;

	public int eventsIndexed;

	public int textureCount;

	public int textureOffset;

	public int texturePathCount;

	public int texturePathOffset;

	public int skinReferenceCount;

	public int skinFamilyCount;

	public int skinFamilyOffset;

	public int bodyPartCount;

	public int bodyPartOffset;

	public int localAttachmentCount;

	public int localAttachmentOffset;

	public int localNodeCount;

	public int localNodeOffset;

	public int localNodeNameOffset;

	public int flexDescCount;

	public int flexDescOffset;

	public int flexControllerCount;

	public int flexControllerOffset;

	public int flexRuleCount;

	public int flexRuleOffset;

	public int ikChainCount;

	public int ikChainOffset;

	public int ruiCount;

	public int ruiOffset;

	public int localPoseParamaterCount;

	public int localPoseParameterOffset;

	public int surfacePropOffset;

	public int keyValueOffset;

	public int keyValueSize;

	public int localIkAutoPlayLockCount;

	public int localIkAutoPlayLockOffset;

	public float mass;

	public int contents;

	public int includeModelCount;

	public int includeModelOffset;

	public int virtualModelP;

	public int boneTableByNameOffset;

	public byte directionalLightDot;

	public byte rootLod;

	public byte allowedRootLodCount;

	public byte unused;

	public float fadeDistance;

	public int flexControllerUiCount;

	public int flexControllerUiOffset;

	public int vertexBaseP;

	public int indexBaseP;

	public int mayaOffset;

	public int sourceBoneTransformCount;

	public int sourceBoneTransformOffset;

	public int illumPositionAttachmentIndex;

	public int linearBoneOffset;

	public int boneFlexDriverCount;

	public int boneFlexDriverOffset;

	public int perTriCollisionOffset;

	public int perTriCount1;

	public int perTriCount2;

	public int perTriCount3;

	public int unkStringOffset;

	public int vtxOffset;

	public int vvdOffset;

	public int vvcOffset;

	public int phyOffset;

	public int vtxSize;

	public int vvdSize;

	public int vvcSize;

	public int phySize;

	public int unkSectionOffset;

	public int unkSectionCount;

	public int unknown05;

	public int unknownOffset06;

	public int[] reserved;

	public string theNameCopy;

	public List<SourceMdlAnimationDesc53> theAnimationDescs;

	public List<SourceMdlAnimBlock> theAnimBlocks;

	public string theAnimBlockRelativePathFileName;

	public List<SourceMdlAttachment> theAttachments;

	public List<SourceMdlBodyPart> theBodyParts;

	public List<SourceMdlBone53> theBones;

	public List<SourceMdlBoneController> theBoneControllers;

	public List<int> theBoneTableByName;

	public List<SourceMdlFlexDesc> theFlexDescs;

	public List<SourceMdlFlexController> theFlexControllers;

	public List<SourceMdlFlexControllerUi> theFlexControllerUis;

	public List<SourceMdlFlexRule> theFlexRules;

	public List<SourceMdlHitboxSet> theHitboxSets;

	public List<SourceMdlIkChain53> theIkChains;

	public List<SourceMdlIkLock> theIkLocks;

	public string theKeyValuesText;

	public List<string> theLocalNodeNames;

	public List<SourceMdlModelGroup> theModelGroups;

	public List<SourceMdlMouth> theMouths;

	public List<SourceMdlPoseParamDesc> thePoseParamDescs;

	public List<SourceMdlSequenceDesc> theSequenceDescs;

	public List<List<short>> theSkinFamilies;

	public string theSurfacePropName;

	public List<string> theTexturePaths;

	public List<SourceMdlTexture> theTextures;

	public string theMayaStrings;

	public RSourcePerTriCollisionHeader52 theDetailedCollision;

	public List<RSourceRuiHeader53> theRuiHeaders;

	public List<RSourceRuiMeshHeader53> theRuiMeshes;

	public int theSectionFrameCount;

	public int theSectionFrameMinFrameCount;

	public bool theModelCommandIsUsed;

	public int theBodyPartIndexThatShouldUseModelCommand;

	public List<FlexFrame> theFlexFrames;

	public List<int> theEyelidFlexFrameIndexes;

	public SortedList<string, int> theBoneNameToBoneIndexMap;

	public SourceMdlAnimationDesc53 theFirstAnimationDesc;

	public SortedList<int, AnimationFrameLine> theFirstAnimationDescFrameLines;

	public bool theProceduralBonesCommandIsUsed;

	public List<SourceMdlWeightList> theWeightLists;

	public List<SourceMdlBoneTransform> theBoneTransforms;

	public SourceMdlLinearBone theLinearBoneTable;

	public SourceMdlFileData53()
	{
		name = new char[64];
		illuminationPosition = new SourceVector();
		reserved = new int[60];
		theBoneNameToBoneIndexMap = new SortedList<string, int>();
		theSectionFrameMinFrameCount = 2000000;
		theFirstAnimationDesc = null;
		theFirstAnimationDescFrameLines = new SortedList<int, AnimationFrameLine>();
		theWeightLists = new List<SourceMdlWeightList>();
	}
}

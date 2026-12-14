#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlFileData49 : SourceMdlFileDataBase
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

	public int includeModelCount;

	public int includeModelOffset;

	public int virtualModelP;

	public int animBlockNameOffset;

	public int animBlockCount;

	public int animBlockOffset;

	public int animBlockModelP;

	public int boneTableByNameOffset;

	public int vertexBaseP;

	public int indexBaseP;

	public byte directionalLightDot;

	public byte rootLod;

	public byte allowedRootLodCount_VERSION48;

	public byte unused;

	public int zeroframecacheindex_VERSION44to47;

	public const int text_SCAL_VERSION44Vindictus = 1279345491;

	public int flexControllerUiCount;

	public int flexControllerUiOffset;

	public double vertAnimFixedPointScale;

	public int surfacePropLookup;

	public int studioHeader2Offset;

	public int unused2;

	public int sourceBoneTransformCount;

	public int sourceBoneTransformOffset;

	public int illumPositionAttachmentNumber;

	public float maxEyeDeflection;

	public int linearBoneOffset;

	public int nameCopyOffset;

	public int boneFlexDriverCount;

	public int boneFlexDriverOffset;

	public int unknownValue;

	public int bodygroupPresetCount;

	public long bodygroupPresetOffset;

	public int[] reserved;

	public List<SourceMdlAnimationDesc49> theAnimationDescs;

	public List<SourceMdlAnimBlock> theAnimBlocks;

	public string theAnimBlockRelativePathFileName;

	public List<SourceMdlAttachment> theAttachments;

	public List<SourceMdlBodygroupPreset> theBodygroupPresets;

	public List<SourceMdlBodyPart> theBodyParts;

	public List<SourceMdlBoneController> theBoneControllers;

	public List<SourceMdlBone> theBones;

	public List<int> theBoneTableByName;

	public List<SourceMdlBoneTransform> theBoneTransforms;

	public List<SourceMdlFlexController> theFlexControllers;

	public List<SourceMdlFlexControllerUi> theFlexControllerUis;

	public List<SourceMdlFlexDesc> theFlexDescs;

	public List<SourceMdlFlexRule> theFlexRules;

	public List<SourceMdlHitboxSet> theHitboxSets;

	public List<SourceMdlIkChain> theIkChains;

	public List<SourceMdlIkLock> theIkLocks;

	public string theKeyValuesText;

	public SourceMdlLinearBone theLinearBoneTable;

	public List<string> theLocalNodeNames;

	public List<List<byte>> theLocalNodes;

	public List<SourceMdlModelGroup> theModelGroups;

	public List<SourceMdlMouth> theMouths;

	public string theNameCopy;

	public List<SourceMdlPoseParamDesc> thePoseParamDescs;

	public List<SourceMdlSequenceDesc> theSequenceDescs;

	public List<List<short>> theSkinFamilies;

	public string theSurfacePropName;

	public List<string> theTexturePaths;

	public List<SourceMdlTexture> theTextures;

	public List<SourceMdlWeightList> theWeightLists;

	public bool theAnimBlockSizeNoStallOptionIsUsed;

	public SortedList<string, int> theBoneNameToBoneIndexMap;

	public List<SourceMdlAnimationDesc49> theCorrectiveAnimationDescs;

	public bool theProceduralBonesCommandIsUsed;

	public int theSectionFrameCount;

	public int theSectionFrameMinFrameCount;

	public SourceMdlFileData49()
	{
		name = new char[64];
		eyePosition = new SourceVector();
		illuminationPosition = new SourceVector();
		hullMinPosition = new SourceVector();
		hullMaxPosition = new SourceVector();
		viewBoundingBoxMinPosition = new SourceVector();
		viewBoundingBoxMaxPosition = new SourceVector();
		reserved = new int[53];
		theBoneNameToBoneIndexMap = new SortedList<string, int>();
		theSectionFrameMinFrameCount = 2000000;
		theWeightLists = new List<SourceMdlWeightList>();
	}
}

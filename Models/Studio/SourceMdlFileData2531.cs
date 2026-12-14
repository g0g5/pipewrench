#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlFileData2531 : SourceMdlFileDataBase
{
	public char[] name;

	public SourceVector eyePosition;

	public SourceVector illuminationPosition;

	public double unknown01;

	public double unknown02;

	public double unknown03;

	public SourceVector hullMinPosition;

	public SourceVector hullMaxPosition;

	public SourceVector viewBoundingBoxMinPosition;

	public SourceVector viewBoundingBoxMaxPosition;

	public int flags;

	public int unknown04;

	public int unknown05;

	public int boneCount;

	public int boneOffset;

	public int boneControllerCount;

	public int boneControllerOffset;

	public int hitBoxSetCount;

	public int hitBoxSetOffset;

	public int localAnimationCount;

	public int localAnimationOffset;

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

	public int unknownCount;

	public int unknownOffset;

	public int includeModelCount;

	public int includeModelOffset;

	public int unknown06;

	public int unknown07;

	public int unknown08;

	public List<SourceMdlAnimationDesc2531> theAnimationDescs;

	public List<SourceMdlAttachment2531> theAttachments;

	public List<SourceMdlBodyPart2531> theBodyParts;

	public List<SourceMdlBone2531> theBones;

	public List<SourceMdlBoneController2531> theBoneControllers;

	public List<SourceMdlFlexDesc> theFlexDescs;

	public List<SourceMdlFlexController> theFlexControllers;

	public List<SourceMdlFlexRule> theFlexRules;

	public List<SourceMdlHitboxSet2531> theHitboxSets;

	public List<SourceMdlIncludeModel2531> theIncludeModels;

	public List<SourceMdlPoseParamDesc2531> thePoseParamDescs;

	public List<SourceMdlSequenceGroup2531> theSequenceGroups;

	public List<SourceMdlSequenceDesc2531> theSequences;

	public List<List<short>> theSkinFamilies;

	public string theSurfacePropName;

	public List<string> theTexturePaths;

	public List<SourceMdlTexture2531> theTextures;

	public List<FlexFrame2531> theFlexFrames;

	public bool theModelCommandIsUsed;

	public bool theProceduralBonesCommandIsUsed;

	public SortedList<string, int> theBoneNameToBoneIndexMap;

	public const int STUDIOHDR_FLAGS_STATIC_PROP = 16;

	public SourceMdlFileData2531()
	{
		name = new char[128];
		eyePosition = new SourceVector();
		illuminationPosition = new SourceVector();
		hullMinPosition = new SourceVector();
		hullMaxPosition = new SourceVector();
		viewBoundingBoxMinPosition = new SourceVector();
		viewBoundingBoxMaxPosition = new SourceVector();
		theBoneNameToBoneIndexMap = new SortedList<string, int>();
		theModelCommandIsUsed = false;
		theProceduralBonesCommandIsUsed = false;
	}
}

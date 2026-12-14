#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlFileData31 : SourceMdlFileDataBase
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

	public int hitboxCount_MDL27to30;

	public int hitboxOffset_MDL27to30;

	public int hitboxSetCount;

	public int hitboxSetOffset;

	public int animationCount;

	public int animationOffset;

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

	public List<SourceMdlAnimationDesc31> theAnimationDescs;

	public List<SourceMdlBodyPart31> theBodyParts;

	public List<SourceMdlBone31> theBones;

	public List<SourceMdlHitbox31> theHitboxes_MDL27to30;

	public List<SourceMdlHitboxSet31> theHitboxSets;

	public List<SourceMdlSequenceDesc31> theSequenceDescs;

	public List<SourceMdlSequenceGroup31> theSequenceGroups;

	public List<List<short>> theSkinFamilies;

	public string theSurfacePropName;

	public List<string> theTexturePaths;

	public List<SourceMdlTexture31> theTextures;

	public bool theModelCommandIsUsed;

	public SortedList<string, int> theBoneNameToBoneIndexMap;

	public SourceMdlAnimationDesc31 theFirstAnimationDesc;

	public SortedList<int, AnimationFrameLine> theFirstAnimationDescFrameLines;

	public SourceMdlFileData31()
	{
		name = new char[64];
		eyePosition = new SourceVector();
		illuminationPosition = new SourceVector();
		hullMinPosition = new SourceVector();
		hullMaxPosition = new SourceVector();
		viewBoundingBoxMinPosition = new SourceVector();
		viewBoundingBoxMaxPosition = new SourceVector();
		theBoneNameToBoneIndexMap = new SortedList<string, int>();
		theFirstAnimationDescFrameLines = new SortedList<int, AnimationFrameLine>();
		theModelCommandIsUsed = false;
	}
}

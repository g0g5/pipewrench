#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlFileData10 : SourceMdlFileDataBase
{
	public char[] name;

	public SourceVector eyePosition;

	public SourceVector hullMinPosition;

	public SourceVector hullMaxPosition;

	public SourceVector viewBoundingBoxMinPosition;

	public SourceVector viewBoundingBoxMaxPosition;

	public int flags;

	public int boneCount;

	public int boneOffset;

	public int boneControllerCount;

	public int boneControllerOffset;

	public int hitboxCount;

	public int hitboxOffset;

	public int sequenceCount;

	public int sequenceOffset;

	public int sequenceGroupCount;

	public int sequenceGroupOffset;

	public int textureCount;

	public int textureOffset;

	public int textureDataOffset;

	public int skinReferenceCount;

	public int skinFamilyCount;

	public int skinOffset;

	public int bodyPartCount;

	public int bodyPartOffset;

	public int attachmentCount;

	public int attachmentOffset;

	public int soundTable;

	public int soundOffset;

	public int soundGroups;

	public int soundGroupOffset;

	public int transitionCount;

	public int transitionOffset;

	public List<SourceMdlAttachment10> theAttachments;

	public List<SourceMdlBodyPart10> theBodyParts;

	public List<SourceMdlBone10> theBones;

	public List<SourceMdlBoneController10> theBoneControllers;

	public List<SourceMdlHitbox10> theHitboxes;

	public List<SourceMdlSequenceDesc10> theSequences;

	public List<SourceMdlSequenceGroupFileHeader10> theSequenceGroupFileHeaders;

	public List<SourceMdlSequenceGroup10> theSequenceGroups;

	public List<List<short>> theSkinFamilies;

	public List<SourceMdlTexture10> theTextures;

	public List<List<byte>> theTransitions;

	public List<SourceBoneTransform10> theBoneTransforms;

	public List<string> theSmdFileNames;

	public SourceMdlFileData10()
	{
		name = new char[64];
		theChecksumIsValid = false;
		eyePosition = new SourceVector();
		hullMinPosition = new SourceVector();
		hullMaxPosition = new SourceVector();
		viewBoundingBoxMinPosition = new SourceVector();
		viewBoundingBoxMaxPosition = new SourceVector();
	}
}

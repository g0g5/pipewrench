#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlFileData06 : SourceMdlFileDataBase
{
	public char[] name;

	public int boneCount;

	public int boneOffset;

	public int boneControllerCount;

	public int boneControllerOffset;

	public int sequenceCount;

	public int sequenceOffset;

	public int textureCount;

	public int textureOffset;

	public int textureDataOffset;

	public int skinReferenceCount;

	public int skinFamilyCount;

	public int skinOffset;

	public int bodyPartCount;

	public int bodyPartOffset;

	public int[] unused;

	public List<SourceMdlBodyPart06> theBodyParts;

	public List<SourceMdlBone06> theBones;

	public List<SourceMdlBoneController06> theBoneControllers;

	public List<SourceMdlSequenceDesc06> theSequences;

	public List<List<short>> theSkins;

	public List<SourceMdlTexture06> theTextures;

	public List<SourceBoneTransform06> theBoneTransforms;

	public SourceMdlFileData06()
	{
		name = new char[64];
		unused = new int[14];
		theChecksumIsValid = false;
	}
}

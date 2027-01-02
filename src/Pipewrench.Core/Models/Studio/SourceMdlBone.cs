#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlBone
{
	public char[] name;

	public int nameOffset;

	public int parentBoneIndex;

	public int[] boneControllerIndex;

	public double[] value;

	public double[] scale;

	public SourceVector position;

	public SourceQuaternion quat;

	public double[] animChannels;

	public SourceVector rotation;

	public SourceVector positionScale;

	public SourceVector rotationScale;

	public SourceVector poseToBoneColumn0;

	public SourceVector poseToBoneColumn1;

	public SourceVector poseToBoneColumn2;

	public SourceVector poseToBoneColumn3;

	public SourceQuaternion qAlignment;

	public int flags;

	public int proceduralRuleType;

	public int proceduralRuleOffset;

	public int physicsBoneIndex;

	public int surfacePropNameOffset;

	public int contents;

	public int[] unused;

	public string theName;

	public SourceMdlAxisInterpBone theAxisInterpBone;

	public SourceMdlQuatInterpBone theQuatInterpBone;

	public SourceMdlAimAtBone theAimAtBone;

	public SourceMdlJiggleBone theJiggleBone;

	public string theSurfacePropName;

	public const int BONE_SCREEN_ALIGN_SPHERE = 8;

	public const int BONE_SCREEN_ALIGN_CYLINDER = 16;

	public const int BONE_WORLD_ALIGN = 32;

	public const int BONE_USED_BY_VERTEX_LOD0 = 1024;

	public const int BONE_USED_BY_VERTEX_LOD1 = 2048;

	public const int BONE_USED_BY_VERTEX_LOD2 = 4096;

	public const int BONE_USED_BY_VERTEX_LOD3 = 8192;

	public const int BONE_USED_BY_VERTEX_LOD4 = 16384;

	public const int BONE_USED_BY_VERTEX_LOD5 = 32768;

	public const int BONE_USED_BY_VERTEX_LOD6 = 65536;

	public const int BONE_USED_BY_VERTEX_LOD7 = 131072;

	public const int BONE_USED_BY_BONE_MERGE = 262144;

	public const int BONE_FIXED_ALIGNMENT = 1048576;

	public const int BONE_HAS_SAVEFRAME_POS = 2097152;

	public const int BONE_HAS_SAVEFRAME_ROT = 4194304;

	public const int BONE_HAS_SAVEFRAME_ROT32 = 8388608;

	public const int STUDIO_PROC_AXISINTERP = 1;

	public const int STUDIO_PROC_QUATINTERP = 2;

	public const int STUDIO_PROC_AIMATBONE = 3;

	public const int STUDIO_PROC_AIMATATTACH = 4;

	public const int STUDIO_PROC_JIGGLE = 5;

	public const int CONTENTS_SOLID = 1;

	public const int CONTENTS_GRATE = 8;

	public const int CONTENTS_MONSTER = 33554432;

	public const int CONTENTS_LADDER = 536870912;

	public SourceMdlBone()
	{
		name = new char[32];
		boneControllerIndex = new int[6];
		value = new double[6];
		scale = new double[6];
		animChannels = new double[7];
		unused = new int[8];
	}
}

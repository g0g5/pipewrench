#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceAniFrameAnim49
{
	public int constantsOffset;

	public int frameOffset;

	public int frameLength;

	public int[] unused;

	public List<byte> theBoneFlags;

	public List<BoneConstantInfo49> theBoneConstantInfos;

	public List<List<BoneFrameDataInfo49>> theBoneFrameDataInfos;

	public const int STUDIO_FRAME_RAWPOS = 1;

	public const int STUDIO_FRAME_RAWROT = 2;

	public const int STUDIO_FRAME_ANIMPOS = 4;

	public const int STUDIO_FRAME_ANIMROT = 8;

	public const int STUDIO_FRAME_FULLANIMPOS = 16;

	public const int STUDIO_FRAME_CONST_POS2 = 32;

	public const int STUDIO_FRAME_CONST_ROT2 = 64;

	public const int STUDIO_FRAME_ANIM_ROT2 = 128;

	public SourceAniFrameAnim49()
	{
		unused = new int[3];
	}
}

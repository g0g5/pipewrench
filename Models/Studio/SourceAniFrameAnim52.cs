#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceAniFrameAnim52
{
	public int constantsOffset;

	public int frameOffset;

	public int frameLength;

	public int oldBoneFlags;

	public int unkDataIndex;

	public int unused;

	public List<byte> theBoneFlags;

	public List<int> theUnknownBytes;

	public List<BoneConstantInfo49> theBoneConstantInfos;

	public List<List<BoneFrameDataInfo49>> theBoneFrameDataInfos;

	public const int STUDIO_FRAME_RAWPOS = 1;

	public const int STUDIO_FRAME_RAWROT = 2;

	public const int STUDIO_FRAME_RAWSCALE = 4;

	public const int STUDIO_FRAME_ANIMPOS = 8;

	public const int STUDIO_FRAME_ANIMROT = 16;

	public const int STUDIO_FRAME_ANIMSCALE = 32;
}

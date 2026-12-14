#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlAnimation06
{
	public int bonePositionCount;

	public int bonePositionOffset;

	public int boneRotationCount;

	public int boneRotationOffset;

	public List<SourceMdlBonePosition06> theRawBonePositions;

	public List<SourceMdlBoneRotation06> theRawBoneRotations;

	public List<SourceBonePostionAndRotation06> theBonePositionsAndRotations;
}

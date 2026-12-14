#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceVtxStrip107
{
	public short indexCount;

	public short indexMeshIndex;

	public short vertexCount;

	public short vertexMeshIndex;

	public byte boneCount;

	public byte flags;

	public short boneStateChangeCount;

	public int boneStateChangeOffset;

	public List<SourceVtxBoneStateChange107> theVtxBoneStateChanges;

	public const byte SourceStripTriList = 1;

	public const byte SourceStripTriStrip = 2;
}

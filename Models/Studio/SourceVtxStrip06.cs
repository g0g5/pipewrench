#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceVtxStrip06
{
	public int indexCount;

	public int indexMeshIndex;

	public int vertexCount;

	public int vertexMeshIndex;

	public short boneCount;

	public byte flags;

	public int boneStateChangeCount;

	public int boneStateChangeOffset;

	public List<SourceVtxBoneStateChange06> theVtxBoneStateChanges;

	public const byte STRIP_IS_TRILIST = 1;

	public const byte STRIP_IS_TRISTRIP = 2;
}

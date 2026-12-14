#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceVtxStrip07
{
	public int indexCount;

	public int indexMeshIndex;

	public int vertexCount;

	public int vertexMeshIndex;

	public short boneCount;

	public byte flags;

	public int boneStateChangeCount;

	public int boneStateChangeOffset;

	public int unknownBytes01;

	public int unknownBytes02;

	public List<SourceVtxBoneStateChange07> theVtxBoneStateChanges;

	public const byte SourceStripTriList = 1;

	public const byte SourceStripTriStrip = 2;
}

#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceVtxStripGroup06
{
	public int vertexCount;

	public int vertexOffset;

	public int indexCount;

	public int indexOffset;

	public int stripCount;

	public int stripOffset;

	public byte flags;

	public List<ushort> theVtxIndexes;

	public List<SourceVtxStrip06> theVtxStrips;

	public List<SourceVtxVertex06> theVtxVertexes;

	public const byte STRIPGROUP_IS_FLEXED = 1;

	public const byte STRIPGROUP_IS_HWSKINNED = 2;
}

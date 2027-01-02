#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceVtxStripGroup107
{
	public short vertexCount;

	public short indexCount;

	public short stripCount;

	public byte flags;

	public byte unknown;

	public int vertexOffset;

	public int indexOffset;

	public int stripOffset;

	public List<ushort> theVtxIndexes;

	public List<SourceVtxStrip107> theVtxStrips;

	public List<SourceVtxVertex107> theVtxVertexes;

	public List<ushort> theVtxVertexesForStaticProp;

	public const byte STRIPGROUP_IS_FLEXED = 1;

	public const byte STRIPGROUP_IS_HWSKINNED = 2;

	public const byte STRIPGROUP_IS_DELTA_FLEXED = 4;

	public const byte STRIPGROUP_SUPPRESS_HW_MORPH = 8;

	public const byte STRIPGROUP_USES_STATIC_PROP_VERTEXES = 16;
}

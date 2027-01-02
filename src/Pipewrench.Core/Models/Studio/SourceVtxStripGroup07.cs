#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceVtxStripGroup07
{
	public int vertexCount;

	public int vertexOffset;

	public int indexCount;

	public int indexOffset;

	public int stripCount;

	public int stripOffset;

	public byte flags;

	public int topologyIndexCount;

	public int topologyIndexOffset;

	public List<SourceVtxVertex07> theVtxVertexes;

	public List<ushort> theVtxIndexes;

	public List<SourceVtxStrip07> theVtxStrips;

	public List<ushort> theVtxTopologyIndexes;

	public const byte SourceStripGroupFlexed = 1;

	public const byte SourceStripGroupHwSkinned = 2;

	public const byte SourceStripGroupDeltaFixed = 4;

	public const byte SourceStripGroupSuppressHwMorph = 8;
}

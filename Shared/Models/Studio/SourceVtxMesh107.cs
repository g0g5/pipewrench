#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceVtxMesh107
{
	public short stripGroupCount;

	public byte flags;

	public byte unknown;

	public int stripGroupOffset;

	public List<SourceVtxStripGroup107> theVtxStripGroups;

	public const byte MESH_IS_TEETH = 1;

	public const byte MESH_IS_EYES = 2;
}

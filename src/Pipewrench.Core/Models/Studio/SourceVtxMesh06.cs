#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceVtxMesh06
{
	public int stripGroupCount;

	public int stripGroupOffset;

	public byte flags;

	public List<SourceVtxStripGroup06> theVtxStripGroups;

	public const byte MESH_IS_TEETH = 1;

	public const byte MESH_IS_EYES = 2;
}

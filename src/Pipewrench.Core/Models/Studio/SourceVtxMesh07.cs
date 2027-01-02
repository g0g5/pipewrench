#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceVtxMesh07
{
	public int stripGroupCount;

	public int stripGroupOffset;

	public byte flags;

	public List<SourceVtxStripGroup07> theVtxStripGroups;

	public const byte SourceMeshTeeth = 1;

	public const byte SourceMeshEyes = 2;
}

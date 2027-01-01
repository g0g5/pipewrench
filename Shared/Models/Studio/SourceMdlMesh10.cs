#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlMesh10
{
	public int faceCount;

	public int faceOffset;

	public int skinref;

	public int normalCount;

	public int normalOffset;

	public List<SourceMeshTriangleStripOrFan10> theStripsAndFans;
}

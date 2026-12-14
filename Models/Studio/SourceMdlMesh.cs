#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlMesh
{
	public int materialIndex;

	public int modelOffset;

	public int vertexCount;

	public int vertexIndexStart;

	public int flexCount;

	public int flexOffset;

	public int materialType;

	public int materialParam;

	public int id;

	public float centerX;

	public float centerY;

	public float centerZ;

	public SourceMdlMeshVertexData vertexData;

	public int[] unused;

	public List<SourceMdlFlex> theFlexes;

	public SourceMdlMesh()
	{
		unused = new int[8];
	}
}

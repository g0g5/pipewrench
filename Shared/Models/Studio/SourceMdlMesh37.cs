#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlMesh37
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

	public SourceVector center;

	public int[] unused;

	public List<SourceMdlFlex37> theFlexes;

	public SourceMdlMesh37()
	{
		center = new SourceVector();
		unused = new int[5];
	}
}

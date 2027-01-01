#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlMeshVertexData
{
	public int modelVertexDataP;

	public int[] lodVertexCount;

	public SourceMdlMeshVertexData()
	{
		lodVertexCount = new int[checked(SourceConstants.MAX_NUM_LODS - 1 + 1)];
	}
}

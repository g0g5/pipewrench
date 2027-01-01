#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceVtxVertex07
{
	public byte[] boneWeightIndex;

	public byte boneCount;

	public ushort originalMeshVertexIndex;

	public byte[] boneId;

	public SourceVtxVertex07()
	{
		checked
		{
			boneWeightIndex = new byte[SourceConstants.MAX_NUM_BONES_PER_VERT - 1 + 1];
			boneId = new byte[SourceConstants.MAX_NUM_BONES_PER_VERT - 1 + 1];
		}
	}
}

#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceVtxVertex06
{
	public static int MAX_NUM_BONES_PER_VERT = 4;

	public byte[] boneWeightIndex;

	public short[] boneIndex;

	public short originalMeshVertexIndex;

	public byte boneCount;

	public SourceVtxVertex06()
	{
		checked
		{
			boneWeightIndex = new byte[MAX_NUM_BONES_PER_VERT - 1 + 1];
			boneIndex = new short[MAX_NUM_BONES_PER_VERT - 1 + 1];
		}
	}
}

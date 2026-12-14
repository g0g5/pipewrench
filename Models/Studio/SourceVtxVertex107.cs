#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceVtxVertex107
{
	public short unknown01;

	public short[] boneIndex;

	public short unknown02;

	public ushort originalMeshVertexIndex;

	public SourceVtxVertex107()
	{
		boneIndex = new short[checked(SourceModel2531.MAX_NUM_BONES_PER_VERT - 1 + 1)];
	}
}

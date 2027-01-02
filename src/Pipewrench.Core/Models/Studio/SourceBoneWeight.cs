#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceBoneWeight
{
	public float[] weight;

	public byte[] bone;

	public byte boneCount;

	public SourceBoneWeight()
	{
		checked
		{
			weight = new float[SourceConstants.MAX_NUM_BONES_PER_VERT - 1 + 1];
			bone = new byte[SourceConstants.MAX_NUM_BONES_PER_VERT - 1 + 1];
		}
	}
}

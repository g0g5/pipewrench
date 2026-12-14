#nullable disable
namespace Pipewrench.Assets.Studio;

internal class RSourceRuiMeshHeader53
{
	public int parentCount;

	public int vertexCount;

	public int faceCount;

	public int parentOffset;

	public int vertexOffset;

	public int vertexMapOffset;

	public int faceOffset;

	public int unk;

	public string[] meshName;

	public RSourceRuiMeshHeader53()
	{
		meshName = new string[checked(parentOffset - 32 + 1)];
	}
}

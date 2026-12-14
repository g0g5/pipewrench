#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlVertex31
{
	public SourceMdlBoneWeight31 boneWeight;

	public SourceVector position;

	public SourceVector normal;

	public double texCoordX;

	public double texCoordY;

	public SourceMdlVertex31()
	{
		boneWeight = new SourceMdlBoneWeight31();
		position = new SourceVector();
		normal = new SourceVector();
	}
}

#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlHitbox32
{
	public int boneIndex;

	public int groupIndex;

	public SourceVector boundingBoxMin;

	public SourceVector boundingBoxMax;

	public string theName;

	public SourceMdlHitbox32()
	{
		boundingBoxMin = new SourceVector();
		boundingBoxMax = new SourceVector();
	}
}

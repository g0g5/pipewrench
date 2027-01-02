#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlHitbox31
{
	public int boneIndex;

	public int groupIndex;

	public SourceVector boundingBoxMin;

	public SourceVector boundingBoxMax;

	public SourceMdlHitbox31()
	{
		boundingBoxMin = new SourceVector();
		boundingBoxMax = new SourceVector();
	}
}

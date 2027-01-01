#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlHitbox10
{
	public int boneIndex;

	public int groupIndex;

	public SourceVector boundingBoxMin;

	public SourceVector boundingBoxMax;

	public SourceMdlHitbox10()
	{
		boundingBoxMin = new SourceVector();
		boundingBoxMax = new SourceVector();
	}
}

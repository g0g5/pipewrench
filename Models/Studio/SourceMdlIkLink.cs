#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlIkLink
{
	public int boneIndex;

	public SourceVector idealBendingDirection;

	public SourceVector unused0;

	public SourceMdlIkLink()
	{
		idealBendingDirection = new SourceVector();
		unused0 = new SourceVector();
	}
}

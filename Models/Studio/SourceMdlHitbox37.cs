#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlHitbox37
{
	public int boneIndex;

	public int groupIndex;

	public SourceVector boundingBoxMin;

	public SourceVector boundingBoxMax;

	public int nameOffset;

	public byte[] unused;

	public string theName;

	public SourceMdlHitbox37()
	{
		boundingBoxMin = new SourceVector();
		boundingBoxMax = new SourceVector();
		unused = new byte[32];
	}
}

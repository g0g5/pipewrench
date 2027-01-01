#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlHitbox
{
	public int boneIndex;

	public int groupIndex;

	public SourceVector boundingBoxMin;

	public SourceVector boundingBoxMax;

	public int nameOffset;

	public int[] unused;

	public SourceVector boundingBoxPitchYawRoll;

	public double unknown;

	public int[] unused_VERSION49;

	public string theName;

	public SourceMdlHitbox()
	{
		unused = new int[8];
		unused_VERSION49 = new int[4];
		boundingBoxMin = new SourceVector();
		boundingBoxMax = new SourceVector();
		boundingBoxPitchYawRoll = new SourceVector();
	}
}

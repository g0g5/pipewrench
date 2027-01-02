#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlAttachment10
{
	public char[] name;

	public int type;

	public int boneIndex;

	public SourceVector attachmentPoint;

	public SourceVector[] vectors;

	public string theName;

	public SourceMdlAttachment10()
	{
		name = new char[32];
		vectors = new SourceVector[3];
	}
}

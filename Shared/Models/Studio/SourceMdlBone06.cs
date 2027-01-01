#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlBone06
{
	public char[] name;

	public int parentBoneIndex;

	public SourceVector position;

	public SourceVector rotation;

	public string theName;

	public SourceMdlBone06()
	{
		name = new char[32];
		position = new SourceVector();
		rotation = new SourceVector();
	}
}

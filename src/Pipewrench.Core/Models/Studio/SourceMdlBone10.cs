#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlBone10
{
	public char[] name;

	public int parentBoneIndex;

	public int flags;

	public int[] boneControllerIndex;

	public SourceVector position;

	public SourceVector rotation;

	public SourceVector positionScale;

	public SourceVector rotationScale;

	public string theName;

	public SourceMdlBone10()
	{
		name = new char[32];
		boneControllerIndex = new int[6];
	}
}

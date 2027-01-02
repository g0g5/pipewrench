#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlAttachment
{
	public char[] name;

	public int type;

	public int bone;

	public SourceVector attachmentPoint;

	public SourceVector[] vectors;

	public int nameOffset;

	public int flags;

	public int localBoneIndex;

	public float localM11;

	public float localM12;

	public float localM13;

	public float localM14;

	public float localM21;

	public float localM22;

	public float localM23;

	public float localM24;

	public float localM31;

	public float localM32;

	public float localM33;

	public float localM34;

	public int[] unused;

	public string theName;

	public SourceMdlAttachment()
	{
		name = new char[32];
		vectors = new SourceVector[3];
		unused = new int[8];
	}
}

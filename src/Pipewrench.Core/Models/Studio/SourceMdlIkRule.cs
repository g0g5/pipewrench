#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlIkRule
{
	public int index;

	public int type;

	public int chain;

	public int bone;

	public int slot;

	public double height;

	public double radius;

	public double floor;

	public SourceVector pos;

	public SourceQuaternion q;

	public int compressedIkErrorOffset;

	public int unused2;

	public int ikErrorIndexStart;

	public int ikErrorOffset;

	public double influenceStart;

	public double influencePeak;

	public double influenceTail;

	public double influenceEnd;

	public double unused3;

	public double contact;

	public double drop;

	public double top;

	public int unused6;

	public int unused7;

	public int unused8;

	public int attachmentNameOffset;

	public int[] unused;

	public string theAttachmentName;

	public SourceMdlCompressedIkError theCompressedIkError;

	public System.Collections.Generic.List<SourceMdlIkError37> theIkErrors;

	public const int IK_SELF = 1;

	public const int IK_WORLD = 2;

	public const int IK_GROUND = 3;

	public const int IK_RELEASE = 4;

	public const int IK_ATTACHMENT = 5;

	public const int IK_UNLATCH = 6;

	public SourceMdlIkRule()
	{
		unused = new int[7];
	}
}

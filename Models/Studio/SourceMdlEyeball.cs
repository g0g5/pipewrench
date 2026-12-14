#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlEyeball
{
	public int nameOffset;

	public int boneIndex;

	public SourceVector org;

	public double zOffset;

	public double radius;

	public SourceVector up;

	public SourceVector forward;

	public int texture;

	public int unused1;

	public double irisScale;

	public int unused2;

	public int[] upperFlexDesc;

	public int[] lowerFlexDesc;

	public double[] upperTarget;

	public double[] lowerTarget;

	public int upperLidFlexDesc;

	public int lowerLidFlexDesc;

	public int[] unused;

	public byte eyeballIsNonFacs;

	public char[] unused3;

	public int[] unused4;

	public string theName;

	public int theTextureIndex;

	public SourceMdlEyeball()
	{
		upperFlexDesc = new int[3];
		lowerFlexDesc = new int[3];
		upperTarget = new double[3];
		lowerTarget = new double[3];
		unused = new int[4];
		unused3 = new char[3];
		unused4 = new int[7];
	}
}

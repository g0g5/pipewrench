#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlEyeball37
{
	public int nameOffset;

	public int boneIndex;

	public SourceVector org;

	public double zOffset;

	public double radius;

	public SourceVector up;

	public SourceVector forward;

	public int texture;

	public int irisMaterial;

	public double irisScale;

	public int glintMaterial;

	public int[] upperFlexDesc;

	public int[] lowerFlexDesc;

	public double[] upperTarget;

	public double[] lowerTarget;

	public int upperLidFlexDesc;

	public int lowerLidFlexDesc;

	public double[] pitch;

	public double[] yaw;

	public string theName;

	public int theTextureIndex;

	public SourceMdlEyeball37()
	{
		org = new SourceVector();
		up = new SourceVector();
		forward = new SourceVector();
		upperFlexDesc = new int[3];
		lowerFlexDesc = new int[3];
		upperTarget = new double[3];
		lowerTarget = new double[3];
		pitch = new double[2];
		yaw = new double[2];
	}
}

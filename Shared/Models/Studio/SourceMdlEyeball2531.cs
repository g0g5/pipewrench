#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlEyeball2531
{
	public int nameOffset;

	public int boneIndex;

	public SourceVector org;

	public double zOffset;

	public double radius;

	public SourceVector up;

	public SourceVector forward;

	public int texture;

	public int iris_material;

	public double iris_scale;

	public int glint_material;

	public int[] upperFlexDesc;

	public int[] lowerFlexDesc;

	public double[] upperTarget;

	public double[] lowerTarget;

	public int upperLidFlexDesc;

	public int lowerLidFlexDesc;

	public double minPitch;

	public double maxPitch;

	public double minYaw;

	public double maxYaw;

	public string theName;

	public SourceMdlEyeball2531()
	{
		org = new SourceVector();
		up = new SourceVector();
		forward = new SourceVector();
		upperFlexDesc = new int[3];
		lowerFlexDesc = new int[3];
		upperTarget = new double[3];
		lowerTarget = new double[3];
	}
}

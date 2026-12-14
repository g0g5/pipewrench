#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlBone2531
{
	public int nameOffset;

	public int parentBoneIndex;

	public int[] boneControllerIndex;

	public SourceVector position;

	public SourceQuaternion rotation;

	public SourceVector positionScale;

	public SourceQuaternion rotationScale;

	public SourceVector poseToBoneColumn0;

	public SourceVector poseToBoneColumn1;

	public SourceVector poseToBoneColumn2;

	public SourceVector poseToBoneColumn3;

	public int flags;

	public int proceduralRuleType;

	public int proceduralRuleOffset;

	public int physicsBoneIndex;

	public int surfacePropNameOffset;

	public int contents;

	public SourceMdlAxisInterpBone2531 theAxisInterpBone;

	public string theName;

	public SourceMdlQuatInterpBone2531 theQuatInterpBone;

	public string theSurfacePropName;

	public const int STUDIO_PROC_AXISINTERP = 1;

	public const int STUDIO_PROC_QUATINTERP = 2;

	public SourceMdlBone2531()
	{
		boneControllerIndex = new int[6];
		position = new SourceVector();
		rotation = new SourceQuaternion();
		positionScale = new SourceVector();
		rotationScale = new SourceQuaternion();
		poseToBoneColumn0 = new SourceVector();
		poseToBoneColumn1 = new SourceVector();
		poseToBoneColumn2 = new SourceVector();
		poseToBoneColumn3 = new SourceVector();
	}
}

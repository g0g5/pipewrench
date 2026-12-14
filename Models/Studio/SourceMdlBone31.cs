#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlBone31
{
	public int nameOffset;

	public int parentBoneIndex;

	public int[] boneControllerIndex;

	public SourceVector position;

	public SourceVector rotation;

	public SourceVector positionScale;

	public SourceVector rotationScale;

	public SourceVector poseToBoneColumn0;

	public SourceVector poseToBoneColumn1;

	public SourceVector poseToBoneColumn2;

	public SourceVector poseToBoneColumn3;

	public int flags;

	public int proceduralRuleType;

	public int proceduralRuleOffset;

	public int physicsBoneIndex;

	public int surfacePropNameOffset;

	public SourceMdlAxisInterpBone theAxisInterpBone;

	public string theName;

	public SourceMdlQuatInterpBone theQuatInterpBone;

	public string theSurfacePropName;

	public const int STUDIO_PROC_AXISINTERP = 1;

	public const int STUDIO_PROC_QUATINTERP = 2;

	public SourceMdlBone31()
	{
		boneControllerIndex = new int[6];
		position = new SourceVector();
		rotation = new SourceVector();
		positionScale = new SourceVector();
		rotationScale = new SourceVector();
		poseToBoneColumn0 = new SourceVector();
		poseToBoneColumn1 = new SourceVector();
		poseToBoneColumn2 = new SourceVector();
		poseToBoneColumn3 = new SourceVector();
	}
}

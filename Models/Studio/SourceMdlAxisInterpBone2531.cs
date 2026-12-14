#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlAxisInterpBone2531
{
	public int controlBoneIndex;

	public int axis;

	public SourceVector[] pos;

	public SourceQuaternion[] quat;

	public SourceMdlAxisInterpBone2531()
	{
		pos = new SourceVector[6];
		quat = new SourceQuaternion[6];
		checked
		{
			int num = pos.Length - 1;
			for (int i = 0; i <= num; i++)
			{
				pos[i] = new SourceVector();
			}
			int num2 = quat.Length - 1;
			for (int j = 0; j <= num2; j++)
			{
				quat[j] = new SourceQuaternion();
			}
		}
	}
}

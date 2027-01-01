#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlQuatInterpInfo2531
{
	public double inverseToleranceAngle;

	public SourceQuaternion trigger;

	public SourceVector pos;

	public SourceQuaternion quat;

	public SourceMdlQuatInterpInfo2531()
	{
		trigger = new SourceQuaternion();
		pos = new SourceVector();
		quat = new SourceQuaternion();
	}
}

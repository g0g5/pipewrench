#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlAutoLayer
{
	public short sequenceIndex;

	public short poseIndex;

	public int flags;

	public double influenceStart;

	public double influencePeak;

	public double influenceTail;

	public double influenceEnd;

	public const int STUDIO_AL_SPLINE = 64;

	public const int STUDIO_AL_XFADE = 128;

	public const int STUDIO_AL_NOBLEND = 512;

	public const int STUDIO_AL_LOCAL = 4096;

	public const int STUDIO_AL_POSE = 16384;
}

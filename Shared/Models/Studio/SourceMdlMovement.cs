#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlMovement
{
	public int endframeIndex;

	public int motionFlags;

	public double v0;

	public double v1;

	public double angle;

	public SourceVector vector;

	public SourceVector position;

	public const int STUDIO_X = 1;

	public const int STUDIO_Y = 2;

	public const int STUDIO_Z = 4;

	public const int STUDIO_XR = 8;

	public const int STUDIO_YR = 16;

	public const int STUDIO_ZR = 32;

	public const int STUDIO_LX = 64;

	public const int STUDIO_LY = 128;

	public const int STUDIO_LZ = 256;

	public const int STUDIO_LXR = 512;

	public const int STUDIO_LYR = 1024;

	public const int STUDIO_LZR = 2048;

	public const int STUDIO_LINEAR = 4096;

	public const int STUDIO_QUADRATIC_MOTION = 8192;
}

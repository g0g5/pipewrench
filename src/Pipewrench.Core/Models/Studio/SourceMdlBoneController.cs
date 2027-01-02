#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlBoneController
{
	public int boneIndex;

	public int type;

	public double startBlah;

	public double endBlah;

	public int restIndex;

	public int inputField;

	public int[] unused;

	public int STUDIO_X;

	public int STUDIO_Y;

	public int STUDIO_Z;

	public int STUDIO_XR;

	public int STUDIO_YR;

	public int STUDIO_ZR;

	public int STUDIO_LX;

	public int STUDIO_LY;

	public int STUDIO_LZ;

	public int STUDIO_LXR;

	public int STUDIO_LYR;

	public int STUDIO_LZR;

	public int STUDIO_LINEAR;

	public int STUDIO_QUADRATIC_MOTION;

	public int STUDIO_TYPES;

	public int STUDIO_RLOOP;

	public string TypeName
	{
		get
		{
			if ((type & STUDIO_X) > 0)
			{
				return "X";
			}
			if ((type & STUDIO_Y) > 0)
			{
				return "Y";
			}
			if ((type & STUDIO_Z) > 0)
			{
				return "Z";
			}
			if ((type & STUDIO_XR) > 0)
			{
				return "XR";
			}
			if ((type & STUDIO_YR) > 0)
			{
				return "YR";
			}
			if ((type & STUDIO_ZR) > 0)
			{
				return "ZR";
			}
			if ((type & STUDIO_LX) > 0)
			{
				return "LX";
			}
			if ((type & STUDIO_LY) > 0)
			{
				return "LY";
			}
			if ((type & STUDIO_LZ) > 0)
			{
				return "LZ";
			}
			if ((type & STUDIO_LXR) > 0)
			{
				return "LXR";
			}
			if ((type & STUDIO_LYR) > 0)
			{
				return "LYR";
			}
			if ((type & STUDIO_LZR) > 0)
			{
				return "LZR";
			}
			if ((type & STUDIO_LINEAR) > 0)
			{
				return "LM";
			}
			if ((type & STUDIO_QUADRATIC_MOTION) > 0)
			{
				return "LQ";
			}
			return "";
		}
	}

	public SourceMdlBoneController()
	{
		unused = new int[8];
		STUDIO_X = 1;
		STUDIO_Y = 2;
		STUDIO_Z = 4;
		STUDIO_XR = 8;
		STUDIO_YR = 16;
		STUDIO_ZR = 32;
		STUDIO_LX = 64;
		STUDIO_LY = 128;
		STUDIO_LZ = 256;
		STUDIO_LXR = 512;
		STUDIO_LYR = 1024;
		STUDIO_LZR = 2048;
		STUDIO_LINEAR = 4096;
		STUDIO_QUADRATIC_MOTION = 8192;
		STUDIO_TYPES = 262143;
		STUDIO_RLOOP = 262144;
	}
}

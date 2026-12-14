#nullable disable
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

[StandardModule]
internal sealed class SourceModule06
{
	public static int STUDIO_X = 1;

	public static int STUDIO_Y = 2;

	public static int STUDIO_Z = 4;

	public static int STUDIO_XR = 8;

	public static int STUDIO_YR = 16;

	public static int STUDIO_ZR = 32;

	public static int STUDIO_LX = 64;

	public static int STUDIO_LY = 128;

	public static int STUDIO_LZ = 256;

	public static int STUDIO_AX = 512;

	public static int STUDIO_AY = 1024;

	public static int STUDIO_AZ = 2048;

	public static int STUDIO_AXR = 4096;

	public static int STUDIO_AYR = 8192;

	public static int STUDIO_AZR = 16384;

	public static int STUDIO_RLOOP = 32768;

	public static string GetControlText(int type)
	{
		if (type == STUDIO_X)
		{
			return "X";
		}
		if (type == STUDIO_Y)
		{
			return "Y";
		}
		if (type == STUDIO_Z)
		{
			return "Z";
		}
		if (type == STUDIO_XR)
		{
			return "XR";
		}
		if (type == STUDIO_YR)
		{
			return "YR";
		}
		if (type == STUDIO_ZR)
		{
			return "ZR";
		}
		if (type == STUDIO_LX)
		{
			return "LX";
		}
		if (type == STUDIO_LY)
		{
			return "LY";
		}
		if (type == STUDIO_LZ)
		{
			return "LZ";
		}
		if (type == STUDIO_AX)
		{
			return "AX";
		}
		if (type == STUDIO_AY)
		{
			return "AY";
		}
		if (type == STUDIO_AZ)
		{
			return "AZ";
		}
		if (type == STUDIO_AXR)
		{
			return "AXR";
		}
		if (type == STUDIO_AYR)
		{
			return "AYR";
		}
		if (type == STUDIO_AZR)
		{
			return "AZR";
		}
		if (type == (STUDIO_XR | STUDIO_RLOOP))
		{
			return "XR";
		}
		if (type == (STUDIO_YR | STUDIO_RLOOP))
		{
			return "YR";
		}
		if (type == (STUDIO_ZR | STUDIO_RLOOP))
		{
			return "ZR";
		}
		return "";
	}

	public static string GetMultipleControlText(int type)
	{
		string result = "";
		if ((type & STUDIO_X) == STUDIO_X)
		{
			result += " X";
		}
		if ((type & STUDIO_Y) == STUDIO_Y)
		{
			result += " Y";
		}
		if ((type & STUDIO_Z) == STUDIO_Z)
		{
			result += " Z";
		}
		if ((type & STUDIO_XR) == STUDIO_XR)
		{
			result += " XR";
		}
		if ((type & STUDIO_YR) == STUDIO_YR)
		{
			result += " YR";
		}
		if ((type & STUDIO_ZR) == STUDIO_ZR)
		{
			result += " ZR";
		}
		if ((type & STUDIO_LX) == STUDIO_LX)
		{
			result += " LX";
		}
		if ((type & STUDIO_LY) == STUDIO_LY)
		{
			result += " LY";
		}
		if ((type & STUDIO_LZ) == STUDIO_LZ)
		{
			result += " LZ";
		}
		if ((type & STUDIO_AX) == STUDIO_AX)
		{
			result += " AX";
		}
		if ((type & STUDIO_AY) == STUDIO_AY)
		{
			result += " AY";
		}
		if ((type & STUDIO_AZ) == STUDIO_AZ)
		{
			result += " AZ";
		}
		if ((type & STUDIO_AXR) == STUDIO_AXR)
		{
			result += " AXR";
		}
		if ((type & STUDIO_AYR) == STUDIO_AYR)
		{
			result += " AYR";
		}
		if ((type & STUDIO_AZR) == STUDIO_AZR)
		{
			result += " AZR";
		}
		return result.Trim();
	}
}

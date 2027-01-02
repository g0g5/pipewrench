#nullable disable
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

[StandardModule]
internal sealed class SourceModule10
{
	public static string[] activityMap = new string[77]
	{
		"ACT_RESET", "ACT_IDLE", "ACT_GUARD", "ACT_WALK", "ACT_RUN", "ACT_FLY", "ACT_SWIM", "ACT_HOP", "ACT_LEAP", "ACT_FALL",
		"ACT_LAND", "ACT_STRAFE_LEFT", "ACT_STRAFE_RIGHT", "ACT_ROLL_LEFT", "ACT_ROLL_RIGHT", "ACT_TURN_LEFT", "ACT_TURN_RIGHT", "ACT_CROUCH", "ACT_CROUCHIDLE", "ACT_STAND",
		"ACT_USE", "ACT_SIGNAL1", "ACT_SIGNAL2", "ACT_SIGNAL3", "ACT_TWITCH", "ACT_COWER", "ACT_SMALL_FLINCH", "ACT_BIG_FLINCH", "ACT_RANGE_ATTACK1", "ACT_RANGE_ATTACK2",
		"ACT_MELEE_ATTACK1", "ACT_MELEE_ATTACK2", "ACT_RELOAD", "ACT_ARM", "ACT_DISARM", "ACT_EAT", "ACT_DIESIMPLE", "ACT_DIEBACKWARD", "ACT_DIEFORWARD", "ACT_DIEVIOLENT",
		"ACT_BARNACLE_HIT", "ACT_BARNACLE_PULL", "ACT_BARNACLE_CHOMP", "ACT_BARNACLE_CHEW", "ACT_SLEEP", "ACT_INSPECT_FLOOR", "ACT_INSPECT_WALL", "ACT_IDLE_ANGRY", "ACT_WALK_HURT", "ACT_RUN_HURT",
		"ACT_HOVER", "ACT_GLIDE", "ACT_FLY_LEFT", "ACT_FLY_RIGHT", "ACT_DETECT_SCENT", "ACT_SNIFF", "ACT_BITE", "ACT_THREAT_DISPLAY", "ACT_FEAR_DISPLAY", "ACT_EXCITED",
		"ACT_SPECIAL_ATTACK1", "ACT_SPECIAL_ATTACK2", "ACT_COMBAT_IDLE", "ACT_WALK_SCARED", "ACT_RUN_SCARED", "ACT_VICTORY_DANCE", "ACT_DIE_HEADSHOT", "ACT_DIE_CHESTSHOT", "ACT_DIE_GUTSHOT", "ACT_DIE_BACKSHOT",
		"ACT_FLINCH_HEAD", "ACT_FLINCH_CHEST", "ACT_FLINCH_STOMACH", "ACT_FLINCH_LEFTARM", "ACT_FLINCH_RIGHTARM", "ACT_FLINCH_LEFTLEG", "ACT_FLINCH_RIGHTLEG"
	};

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
		return "N";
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

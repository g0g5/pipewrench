#nullable disable
using System;

namespace Pipewrench.Assets.Studio;

internal class SourceQuaternion48bitsViaBytes
{
	public byte[] theBytes;

	public const int MISSING_COMPONENT_W = 0;

	public const int MISSING_COMPONENT_X = 1;

	public const int MISSING_COMPONENT_Y = 2;

	public const int MISSING_COMPONENT_Z = 3;

	private SourceQuaternion theQuaternion;

	private bool theQuaternionIsComputed;

	public double x
	{
		get
		{
			ComputeQuaternion();
			return theQuaternion.x;
		}
	}

	public double y
	{
		get
		{
			ComputeQuaternion();
			return theQuaternion.y;
		}
	}

	public double z
	{
		get
		{
			ComputeQuaternion();
			return theQuaternion.z;
		}
	}

	public double w
	{
		get
		{
			ComputeQuaternion();
			return theQuaternion.w;
		}
	}

	public SourceQuaternion quaternion
	{
		get
		{
			ComputeQuaternion();
			return theQuaternion;
		}
	}

	public SourceQuaternion48bitsViaBytes()
	{
		theBytes = new byte[6];
		theQuaternion = new SourceQuaternion();
		theQuaternionIsComputed = false;
	}

	private void ComputeQuaternion()
	{
		if (!theQuaternionIsComputed)
		{
			uint missingComponentIndex;
			double missingComponentSign;
			double a;
			double b;
			double c;
			checked
			{
				uint tempInteger = (uint)(theBytes[1] & 0x7F);
				uint tempInteger2 = theBytes[0];
				uint uIntegerA = (tempInteger << 8) | tempInteger2;
				tempInteger = (uint)(theBytes[3] & 0x7F);
				tempInteger2 = theBytes[2];
				uint uIntegerB = (tempInteger << 8) | tempInteger2;
				tempInteger = (uint)(theBytes[5] & 0x7F);
				tempInteger2 = theBytes[4];
				uint uIntegerC = (tempInteger << 8) | tempInteger2;
				tempInteger = (uint)(theBytes[1] & 0x80);
				tempInteger2 = (uint)(theBytes[3] & 0x80);
				missingComponentIndex = (tempInteger >> 6) | (tempInteger2 >> 7);
				missingComponentSign = (((theBytes[5] & 0x80) <= 0) ? 1.0 : (-1.0));
				a = (double)(unchecked((long)uIntegerA) - 16384L) / 23168.0;
				b = (double)(unchecked((long)uIntegerB) - 16384L) / 23168.0;
				c = (double)(unchecked((long)uIntegerC) - 16384L) / 23168.0;
			}
			if ((ulong)missingComponentIndex == 1)
			{
				theQuaternion.x = GetMissingComponent(a, b, c, missingComponentSign);
				theQuaternion.y = a;
				theQuaternion.z = b;
				theQuaternion.w = c;
			}
			else if ((ulong)missingComponentIndex == 2)
			{
				theQuaternion.x = c;
				theQuaternion.y = GetMissingComponent(a, b, c, missingComponentSign);
				theQuaternion.z = a;
				theQuaternion.w = b;
			}
			else if ((ulong)missingComponentIndex == 3)
			{
				theQuaternion.x = b;
				theQuaternion.y = c;
				theQuaternion.z = GetMissingComponent(a, b, c, missingComponentSign);
				theQuaternion.w = a;
			}
			else if ((ulong)missingComponentIndex == 0)
			{
				theQuaternion.x = a;
				theQuaternion.y = b;
				theQuaternion.z = c;
				theQuaternion.w = GetMissingComponent(a, b, c, missingComponentSign);
			}
		}
	}

	private double GetMissingComponent(double a, double b, double c, double missingComponentSign)
	{
		return Math.Sqrt(1.0 - a * a - b * b - c * c) * missingComponentSign;
	}
}

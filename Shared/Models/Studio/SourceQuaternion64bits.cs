#nullable disable
using System;
using System.Runtime.InteropServices;

namespace Pipewrench.Assets.Studio;

internal class SourceQuaternion64bits
{
	[StructLayout(LayoutKind.Explicit)]
	public struct IntegerAndSingleUnion
	{
		[FieldOffset(0)]
		public int i;

		[FieldOffset(0)]
		public float s;
	}

	public byte[] theBytes;

	public double x
	{
		get
		{
			int byte0 = theBytes[0] & 0xFF;
			int byte1 = (theBytes[1] & 0xFF) << 8;
			int byte2 = (theBytes[2] & 0x1F) << 16;
			IntegerAndSingleUnion bitsResult = default;
			bitsResult.i = byte2 | byte1 | byte0;
			return (double)checked(bitsResult.i - 1048576) * 9.53673861659116E-07;
		}
	}

	public double y
	{
		get
		{
			int byte2 = (theBytes[2] & 0xE0) >> 5;
			int byte3 = (theBytes[3] & 0xFF) << 3;
			int byte4 = (theBytes[4] & 0xFF) << 11;
			int byte5 = (theBytes[5] & 3) << 19;
			IntegerAndSingleUnion bitsResult = default;
			bitsResult.i = byte5 | byte4 | byte3 | byte2;
			return (double)checked(bitsResult.i - 1048576) * 9.53673861659116E-07;
		}
	}

	public double z
	{
		get
		{
			int byte5 = (theBytes[5] & 0xFC) >> 2;
			int byte6 = (theBytes[6] & 0xFF) << 6;
			int byte7 = (theBytes[7] & 0x7F) << 14;
			IntegerAndSingleUnion bitsResult = default;
			bitsResult.i = byte7 | byte6 | byte5;
			return (double)checked(bitsResult.i - 1048576) * 9.53673861659116E-07;
		}
	}

	public double w => Math.Sqrt(1.0 - x * x - y * y - z * z) * wneg;

	public double wneg
	{
		get
		{
			if ((theBytes[7] & 0x80) > 0)
			{
				return -1.0;
			}
			return 1.0;
		}
	}

	public double xRadians
	{
		get
		{
			double cos_a = w;
			double angle = Math.Acos(cos_a) * 2.0;
			double sin_a = Math.Sqrt(1.0 - cos_a * cos_a);
			if (Math.Abs(sin_a) < 5E-06)
			{
				sin_a = 1.0;
			}
			return x / sin_a;
		}
	}

	public double yRadians
	{
		get
		{
			double cos_a = w;
			double angle = Math.Acos(cos_a) * 2.0;
			double sin_a = Math.Sqrt(1.0 - cos_a * cos_a);
			if (Math.Abs(sin_a) < 5E-06)
			{
				sin_a = 1.0;
			}
			return y / sin_a;
		}
	}

	public double zRadians
	{
		get
		{
			double cos_a = w;
			double angle = Math.Acos(cos_a) * 2.0;
			double sin_a = Math.Sqrt(1.0 - cos_a * cos_a);
			if (Math.Abs(sin_a) < 5E-06)
			{
				sin_a = 1.0;
			}
			return z / sin_a;
		}
	}

	public ushort XOffset => BitConverter.ToUInt16(theBytes, 0);

	public ushort YOffset => BitConverter.ToUInt16(theBytes, 2);

	public ushort ZOffset => BitConverter.ToUInt16(theBytes, 4);

	public SourceQuaternion64bits()
	{
		theBytes = new byte[8];
	}
}

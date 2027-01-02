#nullable disable
using System.Runtime.InteropServices;

namespace Pipewrench.Assets.Studio;

internal class SourceFloat16bits
{
	[StructLayout(LayoutKind.Explicit)]
	public struct IntegerAndSingleUnion
	{
		[FieldOffset(0)]
		public int i;

		[FieldOffset(0)]
		public float s;
	}

	private const int float32bias = 127;

	private const int float16bias = 15;

	private const float maxfloat16bits = 65504f;

	private const float half_denorm = 1f / 16384f;

	public ushort the16BitValue;

	public double TheFloatValue
	{
		get
		{
			int sign = GetSign(the16BitValue);
			int floatSign = ((sign != 1) ? 1 : (-1));
			if (IsInfinity(the16BitValue))
			{
				return 65504f * (float)floatSign;
			}
			if (IsNaN(the16BitValue))
			{
				return 0.0;
			}
			int mantissa = GetMantissa(the16BitValue);
			double result;
			if (GetBiasedExponent(the16BitValue) == 0 && mantissa != 0)
			{
				float floatMantissa = (float)mantissa / 1024f;
				result = (float)floatSign * floatMantissa * (1f / 16384f);
			}
			else
			{
				result = GetSingle(the16BitValue);
			}
			return result;
		}
	}

	private int GetMantissa(ushort value)
	{
		return value & 0x3FF;
	}

	private int GetBiasedExponent(ushort value)
	{
		return (value & 0x7C00) >> 10;
	}

	private int GetSign(ushort value)
	{
		return (value & 0x8000) >> 15;
	}

	private float GetSingle(ushort value)
	{
		IntegerAndSingleUnion bitsResult = default;
		bitsResult.i = 0;
		int mantissa = GetMantissa(the16BitValue);
		int biased_exponent = GetBiasedExponent(the16BitValue);
		int sign = GetSign(the16BitValue);
		int resultMantissa = mantissa << 13;
		int resultBiasedExponent = ((biased_exponent != 0) ? (checked(biased_exponent - 15 + 127) << 23) : 0);
		int resultSign = sign << 31;
		bitsResult.i = resultSign | resultBiasedExponent | resultMantissa;
		return bitsResult.s;
	}

	private bool IsInfinity(ushort value)
	{
		int mantissa = GetMantissa(value);
		int biased_exponent = GetBiasedExponent(value);
		return (biased_exponent == 31) & (mantissa == 0);
	}

	private bool IsNaN(ushort value)
	{
		int mantissa = GetMantissa(value);
		int biased_exponent = GetBiasedExponent(value);
		return (biased_exponent == 31) & (mantissa != 0);
	}
}

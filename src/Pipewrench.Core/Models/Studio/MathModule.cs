#nullable disable
using System;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

[StandardModule]
internal sealed class MathModule
{
	private enum EulerParity
	{
		Even,
		Odd
	}

	private enum EulerRepeat
	{
		No,
		Yes
	}

	private enum EulerFrame
	{
		S,
		R
	}

	private const double FLT_EPSILON = 1E-05;

	public static long AlignLong(long currentValue, long alignmentValue)
	{
		return checked((currentValue + alignmentValue - 1) & ~(alignmentValue - 1));
	}

	public static double DegreesToRadians(double degrees)
	{
		return degrees * Math.PI / 180.0;
	}

	public static double RadiansToDegrees(double radians)
	{
		return radians * 180.0 / Math.PI;
	}

	public static void ConvertRotationMatrixToDegrees(float m0, float m1, float m2, float m3, float m4, float m5, float m8, ref double angleX, ref double angleY, ref double angleZ)
	{
		if (m2 < -1f)
		{
			m2 = -1f;
		}
		else if (m2 > 1f)
		{
			m2 = 1f;
		}
		angleY = 0.0 - Math.Asin(Math.Round(m2, 6));
		double c = Math.Cos(angleY);
		angleY = RadiansToDegrees(angleY);
		if (Math.Abs(c) > 0.005)
		{
			double translateX = Math.Round(m8, 6) / c;
			double translateY = Math.Round(0f - m5, 6) / c;
			angleX = RadiansToDegrees(Math.Atan2(translateY, translateX));
			translateX = Math.Round(m0, 6) / c;
			translateY = Math.Round(0f - m1, 6) / c;
			angleZ = RadiansToDegrees(Math.Atan2(translateY, translateX));
		}
		else
		{
			angleX = 0.0;
			double translateX = Math.Round(m4, 6);
			double translateY = Math.Round(m3, 6);
			angleZ = RadiansToDegrees(Math.Atan2(translateY, translateX));
		}
	}

	public static SourceQuaternion EulerAnglesToQuaternion(SourceVector angleVector)
	{
		SourceQuaternion rot = new SourceQuaternion();
		double fPitch = angleVector.x;
		double fYaw = angleVector.y;
		double fRoll = angleVector.z;
		double fSinPitch = Math.Sin(fPitch * 0.5);
		double fCosPitch = Math.Cos(fPitch * 0.5);
		double fSinYaw = Math.Sin(fYaw * 0.5);
		double fCosYaw = Math.Cos(fYaw * 0.5);
		double fSinRoll = Math.Sin(fRoll * 0.5);
		double fCosRoll = Math.Cos(fRoll * 0.5);
		double fCosPitchCosYaw = fCosPitch * fCosYaw;
		double fSinPitchSinYaw = fSinPitch * fSinYaw;
		rot.x = fSinRoll * fCosPitchCosYaw - fCosRoll * fSinPitchSinYaw;
		rot.y = fCosRoll * fSinPitch * fCosYaw + fSinRoll * fCosPitch * fSinYaw;
		rot.z = fCosRoll * fCosPitch * fSinYaw - fSinRoll * fSinPitch * fCosYaw;
		rot.w = fCosRoll * fCosPitchCosYaw + fSinRoll * fSinPitchSinYaw;
		return rot;
	}

	public static void AngleMatrix(double pitchRadians, double yawRadians, double rollRadians, ref SourceVector matrixColumn0, ref SourceVector matrixColumn1, ref SourceVector matrixColumn2, ref SourceVector matrixColumn3)
	{
		double sy = Math.Sin(yawRadians);
		double cy = Math.Cos(yawRadians);
		double sp = Math.Sin(pitchRadians);
		double cp = Math.Cos(pitchRadians);
		double sr = Math.Sin(rollRadians);
		double cr = Math.Cos(rollRadians);
		matrixColumn0.x = cp * cy;
		matrixColumn0.y = cp * sy;
		matrixColumn0.z = 0.0 - sp;
		matrixColumn1.x = sr * sp * cy + cr * (0.0 - sy);
		matrixColumn1.y = sr * sp * sy + cr * cy;
		matrixColumn1.z = sr * cp;
		matrixColumn2.x = cr * sp * cy + (0.0 - sr) * (0.0 - sy);
		matrixColumn2.y = cr * sp * sy + (0.0 - sr) * cy;
		matrixColumn2.z = cr * cp;
		matrixColumn3.x = 0.0;
		matrixColumn3.y = 0.0;
		matrixColumn3.z = 0.0;
	}

	public static void MatrixAnglesInDegrees(SourceVector matrixColumn0, SourceVector matrixColumn1, SourceVector matrixColumn2, SourceVector matrixColumn3, ref double pitchDegrees, ref double yawDegrees, ref double rollDegrees)
	{
		SourceVector forward = new SourceVector();
		SourceVector left = new SourceVector();
		SourceVector up = new SourceVector();
		forward.x = matrixColumn0.x;
		forward.y = matrixColumn0.y;
		forward.z = matrixColumn0.z;
		left.x = matrixColumn1.x;
		left.y = matrixColumn1.y;
		left.z = matrixColumn1.z;
		up.z = matrixColumn2.z;
		double xyDist = Math.Sqrt(forward.x * forward.x + forward.y * forward.y);
		if (xyDist > 0.001)
		{
			yawDegrees = RadiansToDegrees(Math.Atan2(forward.y, forward.x));
			pitchDegrees = RadiansToDegrees(Math.Atan2(0.0 - forward.z, xyDist));
			rollDegrees = RadiansToDegrees(Math.Atan2(left.z, up.z));
		}
		else
		{
			yawDegrees = RadiansToDegrees(Math.Atan2(0.0 - left.x, left.y));
			pitchDegrees = RadiansToDegrees(Math.Atan2(0.0 - forward.z, xyDist));
			rollDegrees = 0.0;
		}
	}

	public static void MatrixAnglesInRadians(SourceVector matrixColumn0, SourceVector matrixColumn1, SourceVector matrixColumn2, SourceVector matrixColumn3, ref double pitchRadians, ref double yawRadians, ref double rollRadians)
	{
		SourceVector forward = new SourceVector();
		SourceVector left = new SourceVector();
		SourceVector up = new SourceVector();
		forward.x = matrixColumn0.x;
		forward.y = matrixColumn0.y;
		forward.z = matrixColumn0.z;
		left.x = matrixColumn1.x;
		left.y = matrixColumn1.y;
		left.z = matrixColumn1.z;
		up.z = matrixColumn2.z;
		double xyDist = Math.Sqrt(forward.x * forward.x + forward.y * forward.y);
		if (xyDist > 0.001)
		{
			yawRadians = Math.Atan2(forward.y, forward.x);
			pitchRadians = Math.Atan2(0.0 - forward.z, xyDist);
			rollRadians = Math.Atan2(left.z, up.z);
		}
		else
		{
			yawRadians = Math.Atan2(0.0 - left.x, left.y);
			pitchRadians = Math.Atan2(0.0 - forward.z, xyDist);
			rollRadians = 0.0;
		}
	}

	public static void R_ConcatTransforms(SourceVector in1_matrixColumn0, SourceVector in1_matrixColumn1, SourceVector in1_matrixColumn2, SourceVector in1_matrixColumn3, SourceVector in2_matrixColumn0, SourceVector in2_matrixColumn1, SourceVector in2_matrixColumn2, SourceVector in2_matrixColumn3, ref SourceVector out_matrixColumn0, ref SourceVector out_matrixColumn1, ref SourceVector out_matrixColumn2, ref SourceVector out_matrixColumn3)
	{
		out_matrixColumn0.x = in1_matrixColumn0.x * in2_matrixColumn0.x + in1_matrixColumn1.x * in2_matrixColumn0.y + in1_matrixColumn2.x * in2_matrixColumn0.z;
		out_matrixColumn1.x = in1_matrixColumn0.x * in2_matrixColumn1.x + in1_matrixColumn1.x * in2_matrixColumn1.y + in1_matrixColumn2.x * in2_matrixColumn1.z;
		out_matrixColumn2.x = in1_matrixColumn0.x * in2_matrixColumn2.x + in1_matrixColumn1.x * in2_matrixColumn2.y + in1_matrixColumn2.x * in2_matrixColumn2.z;
		out_matrixColumn3.x = in1_matrixColumn0.x * in2_matrixColumn3.x + in1_matrixColumn1.x * in2_matrixColumn3.y + in1_matrixColumn2.x * in2_matrixColumn3.z + in1_matrixColumn3.x;
		out_matrixColumn0.y = in1_matrixColumn0.y * in2_matrixColumn0.x + in1_matrixColumn1.y * in2_matrixColumn0.y + in1_matrixColumn2.y * in2_matrixColumn0.z;
		out_matrixColumn1.y = in1_matrixColumn0.y * in2_matrixColumn1.x + in1_matrixColumn1.y * in2_matrixColumn1.y + in1_matrixColumn2.y * in2_matrixColumn1.z;
		out_matrixColumn2.y = in1_matrixColumn0.y * in2_matrixColumn2.x + in1_matrixColumn1.y * in2_matrixColumn2.y + in1_matrixColumn2.y * in2_matrixColumn2.z;
		out_matrixColumn3.y = in1_matrixColumn0.y * in2_matrixColumn3.x + in1_matrixColumn1.y * in2_matrixColumn3.y + in1_matrixColumn2.y * in2_matrixColumn3.z + in1_matrixColumn3.y;
		out_matrixColumn0.z = in1_matrixColumn0.z * in2_matrixColumn0.x + in1_matrixColumn1.z * in2_matrixColumn0.y + in1_matrixColumn2.z * in2_matrixColumn0.z;
		out_matrixColumn1.z = in1_matrixColumn0.z * in2_matrixColumn1.x + in1_matrixColumn1.z * in2_matrixColumn1.y + in1_matrixColumn2.z * in2_matrixColumn1.z;
		out_matrixColumn2.z = in1_matrixColumn0.z * in2_matrixColumn2.x + in1_matrixColumn1.z * in2_matrixColumn2.y + in1_matrixColumn2.z * in2_matrixColumn2.z;
		out_matrixColumn3.z = in1_matrixColumn0.z * in2_matrixColumn3.x + in1_matrixColumn1.z * in2_matrixColumn3.y + in1_matrixColumn2.z * in2_matrixColumn3.z + in1_matrixColumn3.z;
	}

	public static void MatrixInvert(SourceVector in_matrixColumn0, SourceVector in_matrixColumn1, SourceVector in_matrixColumn2, SourceVector in_matrixColumn3, ref SourceVector out_matrixColumn0, ref SourceVector out_matrixColumn1, ref SourceVector out_matrixColumn2, ref SourceVector out_matrixColumn3)
	{
		out_matrixColumn0.x = in_matrixColumn0.x;
		out_matrixColumn1.x = in_matrixColumn0.y;
		out_matrixColumn2.x = in_matrixColumn0.z;
		out_matrixColumn0.y = in_matrixColumn1.x;
		out_matrixColumn1.y = in_matrixColumn1.y;
		out_matrixColumn2.y = in_matrixColumn1.z;
		out_matrixColumn0.z = in_matrixColumn2.x;
		out_matrixColumn1.z = in_matrixColumn2.y;
		out_matrixColumn2.z = in_matrixColumn2.z;
		SourceVector temp = new SourceVector();
		temp.x = in_matrixColumn3.x;
		temp.y = in_matrixColumn3.y;
		temp.z = in_matrixColumn3.z;
		out_matrixColumn3.x = 0.0 - DotProduct(temp, out_matrixColumn0);
		out_matrixColumn3.y = 0.0 - DotProduct(temp, out_matrixColumn1);
		out_matrixColumn3.z = 0.0 - DotProduct(temp, out_matrixColumn2);
	}

	public static double DotProduct(SourceVector vector1, SourceVector vector2)
	{
		return vector1.x * vector2.x + vector1.y * vector2.y + vector1.z * vector2.z;
	}

	public static void VectorCopy(SourceVector input, ref SourceVector output)
	{
		output.x = input.x;
		output.y = input.y;
		output.z = input.z;
	}

	public static SourceVector VectorRotate(SourceVector input, SourceVector matrixColumn0, SourceVector matrixColumn1, SourceVector matrixColumn2, SourceVector matrixColumn3)
	{
		SourceVector output = new SourceVector();
		SourceVector matrixRow0 = new SourceVector();
		SourceVector matrixRow1 = new SourceVector();
		SourceVector matrixRow2 = new SourceVector();
		matrixRow0.x = matrixColumn0.x;
		matrixRow0.y = matrixColumn1.x;
		matrixRow0.z = matrixColumn2.x;
		matrixRow1.x = matrixColumn0.y;
		matrixRow1.y = matrixColumn1.y;
		matrixRow1.z = matrixColumn2.y;
		matrixRow2.x = matrixColumn0.z;
		matrixRow2.y = matrixColumn1.z;
		matrixRow2.z = matrixColumn2.z;
		output.x = DotProduct(input, matrixRow0);
		output.y = DotProduct(input, matrixRow1);
		output.z = DotProduct(input, matrixRow2);
		return output;
	}

	public static SourceVector VectorIRotate(SourceVector input, SourceVector matrixColumn0, SourceVector matrixColumn1, SourceVector matrixColumn2, SourceVector matrixColumn3)
	{
		SourceVector output = new SourceVector();
		output.x = input.x * matrixColumn0.x + input.y * matrixColumn0.y + input.z * matrixColumn0.z;
		output.y = input.x * matrixColumn1.x + input.y * matrixColumn1.y + input.z * matrixColumn1.z;
		output.z = input.x * matrixColumn2.x + input.y * matrixColumn2.y + input.z * matrixColumn2.z;
		return output;
	}

	public static double VectorNormalize(ref SourceVector ioVector)
	{
		double length = 0.0;
		length += ioVector.x * ioVector.x;
		length += ioVector.y * ioVector.y;
		length += ioVector.z * ioVector.z;
		length = Math.Sqrt(length);
		if (length == 0.0)
		{
			return 0.0;
		}
		ioVector.x /= length;
		ioVector.y /= length;
		ioVector.z /= length;
		return length;
	}

	public static SourceVector VectorTransform(SourceVector input, SourceVector matrixColumn0, SourceVector matrixColumn1, SourceVector matrixColumn2, SourceVector matrixColumn3)
	{
		SourceVector output = new SourceVector();
		SourceVector matrixRow0 = new SourceVector();
		SourceVector matrixRow1 = new SourceVector();
		SourceVector matrixRow2 = new SourceVector();
		matrixRow0.x = matrixColumn0.x;
		matrixRow0.y = matrixColumn1.x;
		matrixRow0.z = matrixColumn2.x;
		matrixRow1.x = matrixColumn0.y;
		matrixRow1.y = matrixColumn1.y;
		matrixRow1.z = matrixColumn2.y;
		matrixRow2.x = matrixColumn0.z;
		matrixRow2.y = matrixColumn1.z;
		matrixRow2.z = matrixColumn2.z;
		output.x = DotProduct(input, matrixRow0) + matrixColumn3.x;
		output.y = DotProduct(input, matrixRow1) + matrixColumn3.y;
		output.z = DotProduct(input, matrixRow2) + matrixColumn3.z;
		return output;
	}

	public static SourceVector VectorITransform(SourceVector input, SourceVector matrixColumn0, SourceVector matrixColumn1, SourceVector matrixColumn2, SourceVector matrixColumn3)
	{
		SourceVector output = new SourceVector();
		SourceVector temp = new SourceVector();
		temp.x = input.x - matrixColumn3.x;
		temp.y = input.y - matrixColumn3.y;
		temp.z = input.z - matrixColumn3.z;
		output.x = temp.x * matrixColumn0.x + temp.y * matrixColumn0.y + temp.z * matrixColumn0.z;
		output.y = temp.x * matrixColumn1.x + temp.y * matrixColumn1.y + temp.z * matrixColumn1.z;
		output.z = temp.x * matrixColumn2.x + temp.y * matrixColumn2.y + temp.z * matrixColumn2.z;
		return output;
	}

	public static SourceVector VectorYawRotate(SourceVector input, double yawInRadians)
	{
		SourceVector output = new SourceVector();
		double sy = Math.Sin(yawInRadians);
		double cy = Math.Cos(yawInRadians);
		output.x = input.x * cy - input.y * sy;
		output.y = input.x * sy + input.y * cy;
		output.z = input.z;
		return output;
	}

	public static SourceVector VectorYawRotateXandYSwap(SourceVector input, double yawInRadians)
	{
		SourceVector output = new SourceVector();
		double sy = Math.Sin(yawInRadians);
		double cy = Math.Cos(yawInRadians);
		output.x = input.x * sy + input.y * cy;
		output.y = input.x * cy - input.y * sy;
		output.z = input.z;
		return output;
	}

	public static SourceVector ToEulerAngles(SourceQuaternion q)
	{
		return Eul_FromQuat(q, 0, 1, 2, 0, EulerParity.Even, EulerRepeat.No, EulerFrame.S);
	}

	public static SourceVector ToEulerAngles2531(SourceQuaternion q)
	{
		return Eul_FromQuat(q, 0, 1, 2, 0, EulerParity.Even, EulerRepeat.No, EulerFrame.S);
	}

	private static SourceVector Eul_FromHMatrix(double[,] M, int i, int j, int k, int h, EulerParity parity, EulerRepeat repeat, EulerFrame frame)
	{
		SourceVector ea = new SourceVector();
		if (repeat == EulerRepeat.Yes)
		{
			double sy = Math.Sqrt(M[i, j] * M[i, j] + M[i, k] * M[i, k]);
			if (sy > 0.00016)
			{
				ea.x = Math.Atan2(M[i, j], M[i, k]);
				ea.y = Math.Atan2(sy, M[i, i]);
				ea.z = Math.Atan2(M[j, i], 0.0 - M[k, i]);
			}
			else
			{
				ea.x = Math.Atan2(0.0 - M[j, k], M[j, j]);
				ea.y = Math.Atan2(sy, M[i, i]);
				ea.z = 0.0;
			}
		}
		else
		{
			double cy = Math.Sqrt(M[i, i] * M[i, i] + M[j, i] * M[j, i]);
			if (cy > 0.00016)
			{
				ea.x = Math.Atan2(M[k, j], M[k, k]);
				ea.y = Math.Atan2(0.0 - M[k, i], cy);
				ea.z = Math.Atan2(M[j, i], M[i, i]);
			}
			else
			{
				ea.x = Math.Atan2(0.0 - M[j, k], M[j, j]);
				ea.y = Math.Atan2(0.0 - M[k, i], cy);
				ea.z = 0.0;
			}
		}
		if (parity == EulerParity.Odd)
		{
			ea.x = 0.0 - ea.x;
			ea.y = 0.0 - ea.y;
			ea.z = 0.0 - ea.z;
		}
		if (frame == EulerFrame.R)
		{
			double t = ea.x;
			ea.x = ea.z;
			ea.z = t;
		}
		return ea;
	}

	private static SourceVector Eul_FromQuat(SourceQuaternion q, int i, int j, int k, int h, EulerParity parity, EulerRepeat repeat, EulerFrame frame)
	{
		double[,] M = new double[4, 4];
		double Nq = q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w;
		double s = ((!(Nq > 0.0)) ? 0.0 : (2.0 / Nq));
		double xs = q.x * s;
		double ys = q.y * s;
		double zs = q.z * s;
		double wx = q.w * xs;
		double wy = q.w * ys;
		double wz = q.w * zs;
		double xx = q.x * xs;
		double xy = q.x * ys;
		double xz = q.x * zs;
		double yy = q.y * ys;
		double yz = q.y * zs;
		double zz = q.z * zs;
		M[0, 0] = 1.0 - (yy + zz);
		M[0, 1] = xy - wz;
		M[0, 2] = xz + wy;
		M[1, 0] = xy + wz;
		M[1, 1] = 1.0 - (xx + zz);
		M[1, 2] = yz - wx;
		M[2, 0] = xz - wy;
		M[2, 1] = yz + wx;
		M[2, 2] = 1.0 - (xx + yy);
		M[3, 3] = 1.0;
		return Eul_FromHMatrix(M, i, j, k, h, parity, repeat, frame);
	}
}

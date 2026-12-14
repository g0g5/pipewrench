#nullable disable
using System;

namespace Pipewrench.Assets.Studio;

internal class SourceQuaternion48bits
{
	public ushort theXInput;

	public ushort theYInput;

	public ushort theZWInput;

	public double x => (double)checked(theXInput - 32768) * (1.0 / 32768.0);

	public double y => (double)checked(theYInput - 32768) * (1.0 / 32768.0);

	public double z
	{
		get
		{
			int zInput = theZWInput & 0x7FFF;
			return (double)checked(zInput - 16384) * (1.0 / 16384.0);
		}
	}

	public double w => Math.Sqrt(1.0 - x * x - y * y - z * z) * wneg;

	public double wneg
	{
		get
		{
			if ((theZWInput & 0x8000) > 0)
			{
				return -1.0;
			}
			return 1.0;
		}
	}

	public SourceQuaternion quaternion
	{
		get
		{
			SourceQuaternion aQuaternion = new SourceQuaternion();
			aQuaternion.x = x;
			aQuaternion.y = y;
			aQuaternion.z = z;
			aQuaternion.w = w;
			return aQuaternion;
		}
	}
}

#nullable disable
using System;

namespace Pipewrench.Assets.Studio;

internal class SourceVector
{
	public double x;

	public double y;

	public double z;

	public string debug_text;

	public SourceVector()
	{
		x = 0.0;
		y = 0.0;
		z = 0.0;
	}

	public SourceVector(double iX, double iY, double iZ)
	{
		x = iX;
		y = iY;
		z = iZ;
	}

	public SourceVector CrossProduct(SourceVector otherVector)
	{
		SourceVector crossVector = new SourceVector();
		crossVector.x = y * otherVector.z - z * otherVector.y;
		crossVector.y = z * otherVector.x - x * otherVector.z;
		crossVector.z = x * otherVector.y - y * otherVector.x;
		return crossVector;
	}

	public SourceVector Normalize()
	{
		SourceVector normalVector = new SourceVector();
		double magnitude = Math.Sqrt(x * x + y * y + z * z);
		normalVector.x = x / magnitude;
		normalVector.y = y / magnitude;
		normalVector.z = z / magnitude;
		return normalVector;
	}
}

#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlCompressedIkError
{
	public double[] scale;

	public short[] offset;

	public List<SourceMdlAnimationValue>[] theAnimValues;

	public SourceMdlCompressedIkError()
	{
		scale = new double[6];
		offset = new short[6];
		theAnimValues = new List<SourceMdlAnimationValue>[6];
	}
}

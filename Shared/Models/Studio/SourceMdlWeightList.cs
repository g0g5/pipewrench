#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlWeightList
{
	public string theName;

	public List<double> theWeights;

	public SourceMdlWeightList()
	{
		theWeights = new List<double>();
	}
}

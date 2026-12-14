#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourcePhyEditParamsSection
{
	public string concave;

	public Dictionary<string, List<string>> jointMergeMap;

	public string rootName;

	public float totalMass;
}

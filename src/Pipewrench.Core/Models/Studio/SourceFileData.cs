#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceFileData
{
	public List<UnknownValue> theUnknownValues;

	public SourceFileData()
	{
		theUnknownValues = new List<UnknownValue>();
	}
}

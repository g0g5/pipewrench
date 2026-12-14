#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlBodyPart
{
	public int nameOffset;

	public int modelCount;

	public int @base;

	public int modelOffset;

	public string theName;

	public List<SourceMdlModel> theModels;

	public bool theModelCommandIsUsed;

	public bool theEyeballOptionIsUsed;

	public List<FlexFrame> theFlexFrames;
}

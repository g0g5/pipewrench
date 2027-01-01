#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlIkChain
{
	public int nameOffset;

	public int linkType;

	public int linkCount;

	public int linkOffset;

	public string theName;

	public List<SourceMdlIkLink> theLinks;
}

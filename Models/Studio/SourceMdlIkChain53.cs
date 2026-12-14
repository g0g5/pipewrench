#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlIkChain53
{
	public int nameOffset;

	public int linkType;

	public int linkCount;

	public int linkOffset;

	public float unk;

	public int[] unused;

	public string theName;

	public List<SourceMdlIkLink53> theLinks;

	public SourceMdlIkChain53()
	{
		unused = new int[3];
	}
}

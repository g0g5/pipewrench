#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlBodyPart06
{
	public char[] name;

	public int modelCount;

	public int @base;

	public int modelOffset;

	public string theName;

	public List<SourceMdlModel06> theModels;

	public SourceMdlBodyPart06()
	{
		name = new char[64];
	}
}

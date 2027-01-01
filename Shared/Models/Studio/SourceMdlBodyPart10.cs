#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlBodyPart10
{
	public char[] name;

	public int modelCount;

	public int @base;

	public int modelOffset;

	public string theName;

	public List<SourceMdlModel10> theModels;

	public SourceMdlBodyPart10()
	{
		name = new char[64];
	}
}

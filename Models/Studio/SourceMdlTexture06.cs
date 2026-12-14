#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlTexture06
{
	public char[] fileName;

	public int flags;

	public uint width;

	public uint height;

	public uint dataOffset;

	public string theFileName;

	public List<byte> theData;

	public SourceMdlTexture06()
	{
		fileName = new char[64];
	}
}

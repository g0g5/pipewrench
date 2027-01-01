#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlTexture10
{
	public char[] fileName;

	public int flags;

	public uint width;

	public uint height;

	public uint dataOffset;

	public string theFileName;

	public List<byte> theData;

	public const int STUDIO_NF_FLATSHADE = 1;

	public const int STUDIO_NF_CHROME = 2;

	public const int STUDIO_NF_FULLBRIGHT = 4;

	public const int STUDIO_NF_NOMIPS = 8;

	public const int STUDIO_NF_ALPHA = 16;

	public const int STUDIO_NF_ADDITIVE = 32;

	public const int STUDIO_NF_MASKED = 64;

	public SourceMdlTexture10()
	{
		fileName = new char[64];
	}
}

#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlTexture
{
	public int nameOffset;

	public int flags;

	public int used;

	public int unused1;

	public int materialP;

	public int clientMaterialP;

	public int[] unused;

	public string thePathFileName;

	public SourceMdlTexture()
	{
		unused = new int[10];
	}
}

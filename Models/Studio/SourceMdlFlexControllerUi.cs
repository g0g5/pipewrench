#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlFlexControllerUi
{
	public int nameOffset;

	public int config0;

	public int config1;

	public int config2;

	public byte remapType;

	public byte controlIsStereo;

	public byte[] unused;

	public string theName;

	public SourceMdlFlexControllerUi()
	{
		unused = new byte[2];
	}
}

#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlSequenceGroupFileHeader10
{
	public char[] id;

	public int version;

	public char[] name;

	public int fileSize;

	public long theActualFileSize;

	public SourceMdlSequenceGroupFileHeader10()
	{
		id = new char[4];
		name = new char[64];
	}
}

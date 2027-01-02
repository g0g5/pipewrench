#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlIkLock
{
	public int chainIndex;

	public double posWeight;

	public double localQWeight;

	public int flags;

	public int[] unused;

	public SourceMdlIkLock()
	{
		unused = new int[4];
	}
}

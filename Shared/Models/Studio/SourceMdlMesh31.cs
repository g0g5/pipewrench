#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlMesh31
{
	public int materialIndex;

	public int modelOffset;

	public int vertexCount;

	public int vertexIndexStart;

	public int flexCount;

	public int flexOffset;

	public int materialType;

	public int materialParam;

	public int id;

	public SourceVector center;

	public int[] unused_MDL27;

	public int[] unused;

	public SourceMdlMesh31()
	{
		center = new SourceVector();
		unused_MDL27 = new int[12];
		unused = new int[5];
	}
}

#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlType0Vertex2531
{
	public byte[] weight;

	public byte unknown1;

	public short[] boneIndex;

	public short unknown2;

	public SourceVector position;

	public SourceVector normal;

	public double texCoordU;

	public double texCoordV;

	public SourceMdlType0Vertex2531()
	{
		weight = new byte[3];
		boneIndex = new short[3];
		position = new SourceVector();
		normal = new SourceVector();
	}
}

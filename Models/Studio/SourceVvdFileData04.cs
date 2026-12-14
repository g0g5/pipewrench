#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceVvdFileData04 : SourceFileData
{
	public char[] id;

	public int version;

	public int checksum;

	public int lodCount;

	public int[] lodVertexCount;

	public int fixupCount;

	public int fixupTableOffset;

	public int vertexDataOffset;

	public int tangentDataOffset;

	public List<SourceVvdExtraData04> theExtraDatas;

	public List<SourceVertex>[] theFixedVertexesByLod;

	public List<SourceVvdFixup04> theFixups;

	public List<SourceVector4D> theTangents;

	public List<SourceVertex> theVertexes;

	public SourceVvdFileData04()
	{
		id = new char[4];
		checked
		{
			lodVertexCount = new int[SourceConstants.MAX_NUM_LODS - 1 + 1];
			theFixedVertexesByLod = new List<SourceVertex>[SourceConstants.MAX_NUM_LODS - 1 + 1];
		}
	}
}

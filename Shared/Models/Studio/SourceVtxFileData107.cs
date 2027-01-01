#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceVtxFileData107 : SourceFileData
{
	public int version;

	public int vertexCacheSize;

	public ushort maxBonesPerStrip;

	public ushort maxBonesPerTri;

	public int maxBonesPerVertex;

	public int checksum;

	public int lodCount;

	public int materialReplacementListOffset;

	public int bodyPartCount;

	public int bodyPartOffset;

	public List<SourceVtxBodyPart107> theVtxBodyParts;
}

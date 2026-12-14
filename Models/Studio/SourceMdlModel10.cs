#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlModel10
{
	public char[] name;

	public int type;

	public double boundingRadius;

	public int meshCount;

	public int meshOffset;

	public int vertexCount;

	public int vertexBoneInfoOffset;

	public int vertexOffset;

	public int normalCount;

	public int normalBoneInfoOffset;

	public int normalOffset;

	public int groupCount;

	public int groupOffset;

	public string theSmdFileName;

	public string theName;

	public List<SourceMdlMesh10> theMeshes;

	public List<SourceVector> theNormals;

	public List<int> theNormalBoneInfos;

	public List<SourceVector> theVertexes;

	public List<int> theVertexBoneInfos;

	public SourceMdlModel10()
	{
		name = new char[64];
	}
}

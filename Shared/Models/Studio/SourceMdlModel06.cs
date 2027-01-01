#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlModel06
{
	public char[] name;

	public int type;

	public int unknown01;

	public int unused01;

	public int meshCount;

	public int meshOffset;

	public int vertexCount;

	public int vertexBoneInfoOffset;

	public int normalCount;

	public int normalBoneInfoOffset;

	public int unused02;

	public int modelDataOffset;

	public string theSmdFileName;

	public string theName;

	public List<SourceMdlMesh06> theMeshes;

	public List<int> theNormalBoneInfos;

	public List<int> theVertexBoneInfos;

	public List<SourceMdlModelData06> theModelDatas;

	public SourceMdlModel06()
	{
		name = new char[64];
		theMeshes = new List<SourceMdlMesh06>();
		theNormalBoneInfos = new List<int>();
		theVertexBoneInfos = new List<int>();
		theModelDatas = new List<SourceMdlModelData06>();
	}
}

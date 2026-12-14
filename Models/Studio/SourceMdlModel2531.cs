#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlModel2531
{
	public char[] name;

	public int type;

	public double boundingRadius;

	public int meshCount;

	public int meshOffset;

	public int vertexCount;

	public int vertexOffset;

	public int tangentOffset;

	public int vertexListType;

	public double[] unknown01;

	public double[] unknown02;

	public int attachmentCount;

	public int attachmentOffset;

	public int eyeballCount;

	public int eyeballOffset;

	public int[] unknown03;

	public int unknown01Count;

	public int unknown01Offset;

	public int unknown02Count;

	public int unknown02Offset;

	public List<string> theSmdFileNames;

	public string theName;

	public List<SourceMdlEyeball2531> theEyeballs;

	public List<SourceMdlMesh2531> theMeshes;

	public List<SourceMdlTangent2531> theTangents;

	public List<SourceMdlType0Vertex2531> theVertexesType0;

	public List<SourceMdlType1Vertex2531> theVertexesType1;

	public List<SourceMdlType2Vertex2531> theVertexesType2;

	public const int VLIST_TYPE_SKINNED = 0;

	public const int VLIST_TYPE_UNSKINNED = 1;

	public const int VLIST_TYPE_COMPRESSED = 2;

	public SourceMdlModel2531()
	{
		name = new char[128];
		unknown01 = new double[3];
		unknown02 = new double[3];
		unknown03 = new int[2];
		theSmdFileNames = new List<string>(SourceConstants.MAX_NUM_LODS);
		checked
		{
			int num = SourceConstants.MAX_NUM_LODS - 1;
			for (int i = 0; i <= num; i++)
			{
				theSmdFileNames.Add("");
			}
		}
	}
}

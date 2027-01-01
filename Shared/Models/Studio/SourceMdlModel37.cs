#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlModel37
{
	public char[] name;

	public int type;

	public double boundingRadius;

	public int meshCount;

	public int meshOffset;

	public int vertexCount;

	public int vertexOffset;

	public int tangentOffset;

	public int attachmentCount;

	public int attachmentOffset;

	public int eyeballCount;

	public int eyeballOffset;

	public int[] unused;

	public List<string> theSmdFileNames;

	public List<SourceMdlEyeball37> theEyeballs;

	public List<SourceMdlMesh37> theMeshes;

	public string theName;

	public List<SourceVector4D> theTangents;

	public List<SourceMdlVertex37> theVertexes;

	public SourceMdlModel37()
	{
		name = new char[64];
		unused = new int[8];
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

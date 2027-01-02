#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlModel
{
	public char[] name;

	public int type;

	public float boundingRadius;

	public int meshCount;

	public int meshOffset;

	public int vertexCount;

	public int vertexOffset;

	public int tangentOffset;

	public int attachmentCount;

	public int attachmentOffset;

	public int eyeballCount;

	public int eyeballOffset;

	public SourceMdlModelVertexData vertexData;

	public int[] unused;

	public List<string> theSmdFileNames;

	public List<SourceMdlMesh> theMeshes;

	public List<SourceMdlEyeball> theEyeballs;

	public SourceMdlModel()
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

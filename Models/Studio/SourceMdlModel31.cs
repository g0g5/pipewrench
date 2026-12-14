#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlModel31
{
	public char[] name;

	public int type;

	public double boundingRadius;

	public int meshCount;

	public int meshOffset;

	public int vertexCount;

	public int vertexOffset;

	public int normalOffset_MDL27to30;

	public int tangentOffset;

	public int texCoordOffset_MDL27to30;

	public int boneWeightsOffset_MDL27to30;

	public int attachmentCount;

	public int attachmentOffset;

	public int eyeballCount;

	public int eyeballOffset;

	public List<string> theSmdFileNames;

	public List<SourceMdlMesh31> theMeshes;

	public string theName;

	public List<SourceVector4D> theTangents;

	public List<SourceMdlVertex31> theVertexes;

	public SourceMdlModel31()
	{
		name = new char[64];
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

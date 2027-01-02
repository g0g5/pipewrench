#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourcePhyConvexMesh
{
	public int flags;

	public int theBoneIndex;

	public List<SourcePhyFace> theFaces;

	public List<SourcePhyVertex> theVertices;

	public SourcePhyConvexMesh()
	{
		theFaces = new List<SourcePhyFace>();
		theVertices = new List<SourcePhyVertex>();
	}
}

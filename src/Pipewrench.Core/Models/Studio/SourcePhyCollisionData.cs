#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourcePhyCollisionData
{
	public int size;

	public List<SourcePhyConvexMesh> theConvexMeshes;

	public List<SourcePhyVertex> theVertices;
}

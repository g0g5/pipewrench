#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlHitboxSet
{
	public int nameOffset;

	public int hitboxCount;

	public int hitboxOffset;

	public string theName;

	public List<SourceMdlHitbox> theHitboxes;
}

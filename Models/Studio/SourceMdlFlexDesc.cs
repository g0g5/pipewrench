#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlFlexDesc
{
	public int nameOffset;

	public string theName;

	public bool theDescIsUsedByFlex;

	public bool theDescIsUsedByFlexRule;

	public bool theDescIsUsedByEyelid;

	public SourceMdlFlexDesc()
	{
		theDescIsUsedByFlex = false;
		theDescIsUsedByFlexRule = false;
		theDescIsUsedByEyelid = false;
	}
}

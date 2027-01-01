#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceVector48bits
{
	public SourceFloat16bits theXInput;

	public SourceFloat16bits theYInput;

	public SourceFloat16bits theZInput;

	public double x => theXInput.TheFloatValue;

	public double y => theYInput.TheFloatValue;

	public double z => theZInput.TheFloatValue;

	public SourceVector48bits()
	{
		theXInput = new SourceFloat16bits();
		theYInput = new SourceFloat16bits();
		theZInput = new SourceFloat16bits();
	}
}

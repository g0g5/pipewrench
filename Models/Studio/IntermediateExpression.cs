#nullable disable
namespace Pipewrench.Assets.Studio;

internal class IntermediateExpression
{
	public string theExpression;

	public int thePrecedence;

	public IntermediateExpression(string iExpression, int iPrecedence)
	{
		theExpression = iExpression;
		thePrecedence = iPrecedence;
	}
}

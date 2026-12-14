#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourcePhyVertex
{
	public SourceVector vertex;

	private SourceVector theNormal;

	private bool theNormalIsNormalized;

	public SourceVector Normal
	{
		get
		{
			if (!theNormalIsNormalized)
			{
				MathModule.VectorNormalize(ref theNormal);
				theNormalIsNormalized = true;
			}
			return theNormal;
		}
	}

	public SourceVector UnnormalizedNormal => theNormal;

	public SourcePhyVertex()
	{
		vertex = new SourceVector();
		theNormal = new SourceVector();
		theNormalIsNormalized = false;
	}
}

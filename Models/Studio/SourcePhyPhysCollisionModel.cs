#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourcePhyPhysCollisionModel
{
	public int theIndex;

	public string theName;

	public bool theParentIsValid;

	public string theParentName;

	public float theMass;

	public string theSurfaceProp;

	public float theDamping;

	public float theRotDamping;

	public bool theDragCoefficientIsValid;

	public float theDragCoefficient;

	public float theInertia;

	public float theVolume;

	public bool theMassBiasIsValid;

	public float theMassBias;

	public bool theRollingDragCoefficientIsValid;

	public float theRollingDragCoefficient;

	public SourcePhyPhysCollisionModel()
	{
		theParentIsValid = false;
		theDragCoefficientIsValid = false;
		theMassBiasIsValid = false;
		theRollingDragCoefficientIsValid = false;
	}
}

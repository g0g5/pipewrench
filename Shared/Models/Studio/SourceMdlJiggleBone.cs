#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlJiggleBone
{
	public int flags;

	public double length;

	public double tipMass;

	public double yawStiffness;

	public double yawDamping;

	public double pitchStiffness;

	public double pitchDamping;

	public double alongStiffness;

	public double alongDamping;

	public double angleLimit;

	public double minYaw;

	public double maxYaw;

	public double yawFriction;

	public double yawBounce;

	public double minPitch;

	public double maxPitch;

	public double pitchFriction;

	public double pitchBounce;

	public double baseMass;

	public double baseStiffness;

	public double baseDamping;

	public double baseMinLeft;

	public double baseMaxLeft;

	public double baseLeftFriction;

	public double baseMinUp;

	public double baseMaxUp;

	public double baseUpFriction;

	public double baseMinForward;

	public double baseMaxForward;

	public double baseForwardFriction;

	public double boingImpactSpeed;

	public double boingImpactAngle;

	public double boingDampingRate;

	public double boingFrequency;

	public double boingAmplitude;

	public const int JIGGLE_IS_FLEXIBLE = 1;

	public const int JIGGLE_IS_RIGID = 2;

	public const int JIGGLE_HAS_YAW_CONSTRAINT = 4;

	public const int JIGGLE_HAS_PITCH_CONSTRAINT = 8;

	public const int JIGGLE_HAS_ANGLE_CONSTRAINT = 16;

	public const int JIGGLE_HAS_LENGTH_CONSTRAINT = 32;

	public const int JIGGLE_HAS_BASE_SPRING = 64;

	public const int JIGGLE_IS_BOING = 128;
}

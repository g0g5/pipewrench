#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlAnimation
{
	public byte boneIndex;

	public byte flags;

	public short nextSourceMdlAnimationOffset;

	public double positionScale;

	public short unk;

	public SourceFloat16bits PosX;

	public SourceFloat16bits PosY;

	public SourceFloat16bits PosZ;

	public SourceFloat16bits ScaleX;

	public SourceFloat16bits ScaleY;

	public SourceFloat16bits ScaleZ;

	public int nextTitanfall2MdlAnimationOffset;

	public const int STUDIO_ANIM_RAWPOS = 1;

	public const int STUDIO_ANIM_RAWROT = 2;

	public const int STUDIO_ANIM_ANIMPOS = 4;

	public const int STUDIO_ANIM_ANIMROT = 8;

	public const int STUDIO_ANIM_DELTA = 16;

	public const int STUDIO_ANIM_RAWROT2 = 32;

	public const int STUDIO_ANIM_DELTA_53 = 1;

	public const int STUDIO_ANIM_RAWPOS_53 = 2;

	public const int STUDIO_ANIM_RAWROT_53 = 4;

	public const int STUDIO_ANIM_RAWSCALE_53 = 8;

	public const int STUDIO_ANIM_UNKFLAG_53 = 16;

	public SourceMdlAnimationValuePointer theRotV;

	public SourceMdlAnimationValuePointer thePosV;

	public SourceQuaternion48bits theRot48bits;

	public SourceQuaternion64bits theRot64bits;

	public SourceVector48bits thePos;
}

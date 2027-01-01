#nullable disable
using System.Runtime.InteropServices;

namespace Pipewrench.Assets.Studio;

[StructLayout(LayoutKind.Explicit)]
internal struct SourceMdlAnimationValue
{
	[FieldOffset(0)]
	public byte valid;

	[FieldOffset(1)]
	public byte total;

	[FieldOffset(0)]
	public short value;
}

#nullable disable
using System.Runtime.InteropServices;

namespace Pipewrench.Assets.Studio;

[StructLayout(LayoutKind.Explicit)]
internal class SourceMdlAnimationValue10
{
	[FieldOffset(0)]
	public byte valid;

	[FieldOffset(1)]
	public byte total;

	[FieldOffset(0)]
	public short value;
}

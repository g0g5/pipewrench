#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlFlex
{
	public int flexDescIndex;

	public double target0;

	public double target1;

	public double target2;

	public double target3;

	public int vertCount;

	public int vertOffset;

	public int flexDescPartnerIndex;

	public byte vertAnimType;

	public char[] unusedChar;

	public int[] unused;

	public List<SourceMdlVertAnim> theVertAnims;

	public byte STUDIO_VERT_ANIM_NORMAL;

	public byte STUDIO_VERT_ANIM_WRINKLE;

	public SourceMdlFlex()
	{
		unusedChar = new char[3];
		unused = new int[6];
		STUDIO_VERT_ANIM_NORMAL = 0;
		STUDIO_VERT_ANIM_WRINKLE = 1;
	}
}

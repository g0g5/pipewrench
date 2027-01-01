#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlAnimationValuePointer
{
	public short animXValueOffset;

	public short animYValueOffset;

	public short animZValueOffset;

	public List<SourceMdlAnimationValue> theAnimXValues;

	public List<SourceMdlAnimationValue> theAnimYValues;

	public List<SourceMdlAnimationValue> theAnimZValues;
}

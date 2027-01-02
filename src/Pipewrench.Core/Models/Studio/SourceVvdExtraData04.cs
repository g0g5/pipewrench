#nullable disable
using System.Collections.Generic;
using System.ComponentModel;

namespace Pipewrench.Assets.Studio;

internal class SourceVvdExtraData04
{
	public enum ExtraVertexAttributeType
	{
		[Description("STUDIO_EXTRA_ATTRIBUTE_TEXCOORD0")]
		STUDIO_EXTRA_ATTRIBUTE_TEXCOORD0,
		[Description("STUDIO_EXTRA_ATTRIBUTE_TEXCOORD1")]
		STUDIO_EXTRA_ATTRIBUTE_TEXCOORD1,
		[Description("STUDIO_EXTRA_ATTRIBUTE_TEXCOORD2")]
		STUDIO_EXTRA_ATTRIBUTE_TEXCOORD2,
		[Description("STUDIO_EXTRA_ATTRIBUTE_TEXCOORD3")]
		STUDIO_EXTRA_ATTRIBUTE_TEXCOORD3,
		[Description("STUDIO_EXTRA_ATTRIBUTE_TEXCOORD4")]
		STUDIO_EXTRA_ATTRIBUTE_TEXCOORD4,
		[Description("STUDIO_EXTRA_ATTRIBUTE_TEXCOORD5")]
		STUDIO_EXTRA_ATTRIBUTE_TEXCOORD5,
		[Description("STUDIO_EXTRA_ATTRIBUTE_TEXCOORD6")]
		STUDIO_EXTRA_ATTRIBUTE_TEXCOORD6,
		[Description("STUDIO_EXTRA_ATTRIBUTE_TEXCOORD7")]
		STUDIO_EXTRA_ATTRIBUTE_TEXCOORD7
	}

	public ExtraVertexAttributeType type;

	public int offset;

	public int bytesPerVertex;

	public List<SourceTextureCoordinates> theTextureCoordinates;
}

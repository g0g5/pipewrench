#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlAnimationDesc49 : SourceMdlAnimationDescBase
{
	public int baseHeaderOffset;

	public int nameOffset;

	public float fps;

	public int flags;

	public int frameCount;

	public int movementCount;

	public int movementOffset;

	public int ikRuleZeroFrameOffset_VERSION49;

	public int[] unused1;

	public int animBlock;

	public int animOffset;

	public int ikRuleCount;

	public int ikRuleOffset;

	public int animblockIkRuleOffset;

	public int localHierarchyCount;

	public int localHierarchyOffset;

	public int sectionOffset;

	public int sectionFrameCount;

	public short spanFrameCount;

	public short spanCount;

	public int spanOffset;

	public float spanStallTime;

	public List<List<SourceMdlAnimation>> theSectionsOfAnimations;

	public List<SourceAniFrameAnim49> theSectionsOfFrameAnim;

	public List<SourceMdlIkRule> theIkRules;

	public List<SourceMdlAnimationSection> theSections;

	public List<SourceMdlMovement> theMovements;

	public List<SourceMdlLocalHierarchy> theLocalHierarchies;

	public bool theAnimIsLinkedToSequence;

	public List<SourceMdlSequenceDesc> theLinkedSequences;

	public long theOffsetStart;

	public string theCorrectiveAnimationName;

	public const int STUDIO_LOOPING = 1;

	public const int STUDIO_SNAP = 2;

	public const int STUDIO_DELTA = 4;

	public const int STUDIO_AUTOPLAY = 8;

	public const int STUDIO_POST = 16;

	public const int STUDIO_ALLZEROS = 32;

	public const int STUDIO_CYCLEPOSE = 128;

	public const int STUDIO_REALTIME = 256;

	public const int STUDIO_LOCAL = 512;

	public const int STUDIO_HIDDEN = 1024;

	public const int STUDIO_OVERRIDE = 2048;

	public const int STUDIO_ACTIVITY = 4096;

	public const int STUDIO_EVENT = 8192;

	public const int STUDIO_WORLD = 16384;

	public const int STUDIO_FRAMEANIM = 64;

	public const int STUDIO_NOFORCELOOP = 32768;

	public const int STUDIO_EVENT_CLIENT = 65536;

	public SourceMdlAnimationDesc49()
	{
		unused1 = new int[5];
		theLinkedSequences = new List<SourceMdlSequenceDesc>();
		theCorrectiveAnimationName = "";
	}
}

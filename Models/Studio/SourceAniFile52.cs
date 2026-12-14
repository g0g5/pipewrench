#nullable disable
using System;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceAniFile52 : SourceMdlFile52
{
	protected SourceMdlFileData52 theRealMdlFileData;

	public SourceAniFile52(BinaryReader aniFileReader, SourceFileData aniFileData, SourceFileData mdlFileData)
	{
		theInputFileReader = aniFileReader;
		theMdlFileData = (SourceMdlFileData52)aniFileData;
		theRealMdlFileData = (SourceMdlFileData52)mdlFileData;
		theMdlFileData.theBones = theRealMdlFileData.theBones;
	}

	public void ReadAnimationAniBlocks()
	{
		if (theRealMdlFileData.theAnimationDescs == null)
		{
			return;
		}
		checked
		{
			int num = theRealMdlFileData.theAnimationDescs.Count - 1;
			for (int anAnimDescIndex = 0; anAnimDescIndex <= num; anAnimDescIndex++)
			{
				SourceMdlAnimationDesc52 anAnimationDesc = theRealMdlFileData.theAnimationDescs[anAnimDescIndex];
				long animBlockInputFileStreamPosition = theRealMdlFileData.theAnimBlocks[anAnimationDesc.animBlock].dataStart;
				long animBlockInputFileStreamEndPosition = theRealMdlFileData.theAnimBlocks[anAnimationDesc.animBlock].dataEnd;
				{
					if (anAnimationDesc.theSections != null && anAnimationDesc.theSections.Count > 0)
					{
						int sectionCount = anAnimationDesc.theSections.Count;
						int num2 = sectionCount - 1;
						for (int sectionIndex = 0; sectionIndex <= num2; sectionIndex++)
						{
							if (anAnimationDesc.theSections[sectionIndex].animBlock > 0)
							{
								int sectionFrameCount = ((sectionIndex >= sectionCount - 2) ? (anAnimationDesc.frameCount - (sectionCount - 2) * anAnimationDesc.sectionFrameCount) : anAnimationDesc.sectionFrameCount);
								animBlockInputFileStreamPosition = theRealMdlFileData.theAnimBlocks[anAnimationDesc.theSections[sectionIndex].animBlock].dataStart;
								animBlockInputFileStreamEndPosition = theRealMdlFileData.theAnimBlocks[anAnimationDesc.theSections[sectionIndex].animBlock].dataEnd;
								ReadAniAnimation(animBlockInputFileStreamPosition + anAnimationDesc.theSections[sectionIndex].animOffset, animBlockInputFileStreamEndPosition + anAnimationDesc.theSections[sectionIndex].animOffset, anAnimationDesc, sectionFrameCount, sectionIndex, (sectionIndex >= sectionCount - 2) | (anAnimationDesc.frameCount == (sectionIndex + 1) * anAnimationDesc.sectionFrameCount));
							}
						}
					}
					else if (anAnimationDesc.animBlock > 0)
					{
						int sectionIndex = 0;
						ReadAniAnimation(animBlockInputFileStreamPosition + anAnimationDesc.animOffset, animBlockInputFileStreamEndPosition + anAnimationDesc.animOffset, anAnimationDesc, anAnimationDesc.frameCount, sectionIndex, lastSectionIsBeingRead: true);
					}
					if (anAnimationDesc.animBlock > 0)
					{
						ReadMdlIkRules(animBlockInputFileStreamPosition + anAnimationDesc.animblockIkRuleOffset, anAnimationDesc);
						ReadLocalHierarchies(animBlockInputFileStreamPosition, anAnimationDesc);
					}
				}
			}
		}
	}

	private void ReadAniAnimation(long aniFileInputFileStreamPosition, long aniFileStreamEndPosition, SourceMdlAnimationDesc52 anAnimationDesc, int sectionFrameCount, int sectionIndex, bool lastSectionIsBeingRead)
	{
		ReadAnimationFrameByBone(aniFileInputFileStreamPosition, anAnimationDesc, sectionFrameCount, sectionIndex, lastSectionIsBeingRead);
	}
}

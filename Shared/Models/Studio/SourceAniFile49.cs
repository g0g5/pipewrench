#nullable disable
using System;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceAniFile49 : SourceMdlFile49
{
	protected SourceMdlFileData49 theRealMdlFileData;

	public SourceAniFile49(BinaryReader aniFileReader, SourceFileData aniFileData, SourceFileData mdlFileData)
	{
		theInputFileReader = aniFileReader;
		theMdlFileData = (SourceMdlFileData49)aniFileData;
		theRealMdlFileData = (SourceMdlFileData49)mdlFileData;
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
			foreach (SourceMdlAnimationDesc49 anAnimationDesc in theRealMdlFileData.theAnimationDescs)
			{
				{
					long animBlockInputFileStreamPosition = theRealMdlFileData.theAnimBlocks[anAnimationDesc.animBlock].dataStart;
					if (anAnimationDesc.theSections != null && anAnimationDesc.theSections.Count > 0)
					{
						int sectionCount = anAnimationDesc.theSections.Count;
						int num = sectionCount - 1;
						for (int sectionIndex = 0; sectionIndex <= num; sectionIndex++)
						{
							SourceMdlAnimationSection section = anAnimationDesc.theSections[sectionIndex];
							if (section.animBlock > 0)
							{
								int sectionFrameCount = ((sectionIndex >= sectionCount - 2) ? (anAnimationDesc.frameCount - (sectionCount - 2) * anAnimationDesc.sectionFrameCount) : anAnimationDesc.sectionFrameCount);
								animBlockInputFileStreamPosition = theRealMdlFileData.theAnimBlocks[section.animBlock].dataStart;
								ReadAnimationFrames(animBlockInputFileStreamPosition + section.animOffset, anAnimationDesc, sectionFrameCount, sectionIndex, (sectionIndex >= sectionCount - 2) | (anAnimationDesc.frameCount == (sectionIndex + 1) * anAnimationDesc.sectionFrameCount));
							}
						}
					}
					else if (anAnimationDesc.animBlock > 0)
					{
						int sectionIndex = 0;
						ReadAnimationFrames(animBlockInputFileStreamPosition + anAnimationDesc.animOffset, anAnimationDesc, anAnimationDesc.frameCount, sectionIndex, lastSectionIsBeingRead: true);
					}
					if (theMdlFileData.version != 44 && anAnimationDesc.animBlock > 0)
					{
						ReadMdlIkRules(animBlockInputFileStreamPosition + anAnimationDesc.animblockIkRuleOffset, anAnimationDesc);
						ReadLocalHierarchies(animBlockInputFileStreamPosition, anAnimationDesc);
					}
				}
			}
		}
	}
}

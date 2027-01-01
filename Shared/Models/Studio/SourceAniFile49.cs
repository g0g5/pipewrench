#nullable disable
using System.IO;

namespace Pipewrench.Assets.Studio;

internal class SourceAniFile49 : SourceMdlFile49
{
	private readonly SourceMdlFileData49 main;

	public SourceAniFile49(BinaryReader aniFileReader, SourceMdlFileData49 aniFileData, SourceMdlFileData49 mdlFileData)
	{
		theInputFileReader = aniFileReader;
		theMdlFileData = aniFileData;
		main = mdlFileData;
		theMdlFileData.theBones = main.theBones;
	}

	public void ReadAnimationAniBlocks()
	{
		foreach (var desc in main.theAnimationDescs ?? [])
		{
			if (desc.theSections is { Count: > 0 } sections)
			{
				for (int i = 0; i < sections.Count; i++)
				{
					var section = sections[i];
					if (section.animBlock > 0) ReadExternal(desc, i, section.animBlock, section.animOffset);
				}
			}
			else if (desc.animBlock > 0)
			{
				ReadExternal(desc, 0, desc.animBlock, desc.animOffset);
			}

			if (main.version == 44 || desc.animBlock <= 0) continue;
			// IK and local hierarchy data belong to the descriptor's block. Its
			// index can differ from every section's, and offset zero is valid.
			var block = main.theAnimBlocks[desc.animBlock];
			ReadMdlIkRules(block.dataStart, desc, block.dataEnd);
			ReadLocalHierarchies(block.dataStart, desc, block.dataEnd);
		}
	}

	private void ReadExternal(SourceMdlAnimationDesc49 desc, int index, int blockIndex, int offset)
	{
		var block = main.theAnimBlocks[blockIndex];
		if (offset < 0) throw new InvalidDataException("Negative ANI section offset.");
		ReadSection(desc, index, (long)block.dataStart + offset, block.dataEnd);
	}
}

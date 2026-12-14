#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceQcFile
{
	protected List<List<short>> GetSkinFamiliesOfChangedMaterials(List<List<short>> iSkinFamilies)
	{
		int skinReferenceCount = iSkinFamilies[0].Count;
		List<List<short>> skinFamilies = new List<List<short>>(iSkinFamilies.Count);
		checked
		{
			{
				int num = iSkinFamilies.Count - 1;
				for (int skinFamilyIndex = 0; skinFamilyIndex <= num; skinFamilyIndex++)
				{
					List<short> textureFileNameIndexes = new List<short>(skinReferenceCount);
					skinFamilies.Add(textureFileNameIndexes);
				}
				List<short> firstSkinFamily = iSkinFamilies[0];
				int num2 = skinReferenceCount - 1;
				for (int j = 0; j <= num2; j++)
				{
					int num3 = iSkinFamilies.Count - 1;
					for (int i = 1; i <= num3; i++)
					{
						List<short> aSkinFamily = iSkinFamilies[i];
						if (firstSkinFamily[j] != aSkinFamily[j])
						{
							int num4 = iSkinFamilies.Count - 1;
							for (int k = 0; k <= num4; k++)
							{
								aSkinFamily = iSkinFamilies[k];
								List<short> textureFileNameIndexes = skinFamilies[k];
								textureFileNameIndexes.Add(aSkinFamily[j]);
							}
							break;
						}
					}
				}
			}
			return skinFamilies;
		}
	}

	protected List<string> GetTextureGroupSkinFamilyLines(List<List<string>> skinFamilies)
	{
		List<string> lines = new List<string>();
		string line = "";
		checked
		{
			if (StudioDefaults.DecompileQcSkinFamilyOnSingleLineIsChecked)
			{
				List<int> textureFileNameMaxLengths = new List<int>();
				List<string> aSkinFamily = skinFamilies[0];
				int num = aSkinFamily.Count - 1;
				for (int textureFileNameIndex = 0; textureFileNameIndex <= num; textureFileNameIndex++)
				{
					string aTextureFileName = aSkinFamily[textureFileNameIndex];
					int length = aTextureFileName.Length;
					textureFileNameMaxLengths.Add(length);
				}
				int num2 = skinFamilies.Count - 1;
				for (int skinFamilyIndex = 1; skinFamilyIndex <= num2; skinFamilyIndex++)
				{
					aSkinFamily = skinFamilies[skinFamilyIndex];
					int num3 = aSkinFamily.Count - 1;
					for (int i = 0; i <= num3; i++)
					{
						string aTextureFileName = aSkinFamily[i];
						int length = aTextureFileName.Length;
						if (length > textureFileNameMaxLengths[i])
						{
							textureFileNameMaxLengths[i] = length;
						}
					}
				}
				int num4 = skinFamilies.Count - 1;
				for (int j = 0; j <= num4; j++)
				{
					aSkinFamily = skinFamilies[j];
					line = "\t";
					line += "{";
					line += " ";
					int num5 = aSkinFamily.Count - 1;
					for (int k = 0; k <= num5; k++)
					{
						string aTextureFileName = aSkinFamily[k];
						int length = textureFileNameMaxLengths[k];
						line += Strings.LSet("\"" + aTextureFileName + "\"", length + 3);
					}
					line += "}";
					lines.Add(line);
				}
			}
			else
			{
				int num6 = skinFamilies.Count - 1;
				for (int l = 0; l <= num6; l++)
				{
					List<string> aSkinFamily = skinFamilies[l];
					line = "\t";
					line += "{";
					lines.Add(line);
					int num7 = aSkinFamily.Count - 1;
					for (int m = 0; m <= num7; m++)
					{
						string aTextureFileName = aSkinFamily[m];
						line = "\t";
						line += "\t";
						line += "\"";
						line += aTextureFileName;
						line += "\"";
						lines.Add(line);
					}
					line = "\t";
					line += "}";
					lines.Add(line);
				}
			}
			return lines;
		}
	}
}

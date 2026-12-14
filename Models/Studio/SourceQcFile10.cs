#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceQcFile10 : SourceQcFile
{
	private StreamWriter theOutputFileStreamWriter;

	private SourceMdlFileData10 theMdlFileData;

	private string theModelName;

	private string theOutputPath;

	private string theOutputFileNameWithoutExtension;

	public SourceQcFile10(StreamWriter outputFileStream, string outputPathFileName, SourceMdlFileData10 mdlFileData, string modelName)
	{
		theOutputFileStreamWriter = outputFileStream;
		theMdlFileData = mdlFileData;
		theModelName = modelName;
		theOutputPath = FileManager.GetPath(outputPathFileName);
		theOutputFileNameWithoutExtension = Path.GetFileNameWithoutExtension(outputPathFileName);
	}

	public void WriteHeaderComment()
	{
		Common.WriteHeaderComment(theOutputFileStreamWriter);
	}

	public void WriteAttachmentCommand()
	{
		string line = "";
		checked
		{
			if (theMdlFileData.theAttachments != null)
			{
				line = "";
				theOutputFileStreamWriter.WriteLine(line);
				int num = theMdlFileData.theAttachments.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					SourceMdlAttachment10 anAttachment = theMdlFileData.theAttachments[i];
					line = "$attachment ";
					line += i.ToString(StudioDefaults.InternalNumberFormat);
					line += " \"";
					line += theMdlFileData.theBones[anAttachment.boneIndex].theName;
					line += "\"";
					line += " ";
					line += anAttachment.attachmentPoint.x.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += anAttachment.attachmentPoint.y.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += anAttachment.attachmentPoint.z.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	public void WriteBBoxCommand()
	{
		string line = "";
		theOutputFileStreamWriter.WriteLine();
		if (StudioDefaults.DecompileDebugInfoFilesIsChecked)
		{
			line = "// Bounding box or hull. Used for collision with a world object.";
			theOutputFileStreamWriter.WriteLine(line);
		}
		double minX = Math.Round(theMdlFileData.hullMinPosition.x, 3);
		double minY = Math.Round(theMdlFileData.hullMinPosition.y, 3);
		double minZ = Math.Round(theMdlFileData.hullMinPosition.z, 3);
		double maxX = Math.Round(theMdlFileData.hullMaxPosition.x, 3);
		double maxY = Math.Round(theMdlFileData.hullMaxPosition.y, 3);
		double maxZ = Math.Round(theMdlFileData.hullMaxPosition.z, 3);
		line = "";
		line += "$bbox ";
		line += minX.ToString("0.######", StudioDefaults.InternalNumberFormat);
		line += " ";
		line += minY.ToString("0.######", StudioDefaults.InternalNumberFormat);
		line += " ";
		line += minZ.ToString("0.######", StudioDefaults.InternalNumberFormat);
		line += " ";
		line += maxX.ToString("0.######", StudioDefaults.InternalNumberFormat);
		line += " ";
		line += maxY.ToString("0.######", StudioDefaults.InternalNumberFormat);
		line += " ";
		line += maxZ.ToString("0.######", StudioDefaults.InternalNumberFormat);
		theOutputFileStreamWriter.WriteLine(line);
	}

	public void WriteBodyGroupCommand()
	{
		string line = "";
		if (theMdlFileData.theBodyParts == null || theMdlFileData.theBodyParts.Count <= 0)
		{
			return;
		}
		theOutputFileStreamWriter.WriteLine();
		checked
		{
			int num = theMdlFileData.theBodyParts.Count - 1;
			for (int bodyPartIndex = 0; bodyPartIndex <= num; bodyPartIndex++)
			{
				SourceMdlBodyPart10 aBodyPart = theMdlFileData.theBodyParts[bodyPartIndex];
				line = "$bodygroup ";
				line += "\"";
				line += aBodyPart.theName;
				line += "\"";
				theOutputFileStreamWriter.WriteLine(line);
				line = "{";
				theOutputFileStreamWriter.WriteLine(line);
				if (aBodyPart.theModels != null && aBodyPart.theModels.Count > 0)
				{
					int num2 = aBodyPart.theModels.Count - 1;
					for (int modelIndex = 0; modelIndex <= num2; modelIndex++)
					{
						SourceMdlModel10 aBodyModel = aBodyPart.theModels[modelIndex];
						line = "\t";
						if (Operators.CompareString(aBodyModel.theName, "blank", TextCompare: false) == 0)
						{
							line += "blank";
						}
						else
						{
							aBodyModel.theSmdFileName = SourceFileNamesModule.CreateBodyGroupSmdFileName(aBodyModel.theSmdFileName, bodyPartIndex, modelIndex, 0, theModelName, theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex].theName);
							line += "studio ";
							line += "\"";
							line += Path.GetFileNameWithoutExtension(aBodyModel.theSmdFileName);
							line += "\"";
						}
						theOutputFileStreamWriter.WriteLine(line);
					}
				}
				line = "}";
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
	}

	public void WriteCBoxCommand()
	{
		string line = "";
		theOutputFileStreamWriter.WriteLine();
		if (StudioDefaults.DecompileDebugInfoFilesIsChecked)
		{
			line = "// Clipping box or view bounding box.";
			theOutputFileStreamWriter.WriteLine(line);
		}
		double minX = Math.Round(theMdlFileData.viewBoundingBoxMinPosition.x, 3);
		double minY = Math.Round(theMdlFileData.viewBoundingBoxMinPosition.y, 3);
		double minZ = Math.Round(theMdlFileData.viewBoundingBoxMinPosition.z, 3);
		double maxX = Math.Round(theMdlFileData.viewBoundingBoxMaxPosition.x, 3);
		double maxY = Math.Round(theMdlFileData.viewBoundingBoxMaxPosition.y, 3);
		double maxZ = Math.Round(theMdlFileData.viewBoundingBoxMaxPosition.z, 3);
		line = "$cbox ";
		line += minX.ToString("0.######", StudioDefaults.InternalNumberFormat);
		line += " ";
		line += minY.ToString("0.######", StudioDefaults.InternalNumberFormat);
		line += " ";
		line += minZ.ToString("0.######", StudioDefaults.InternalNumberFormat);
		line += " ";
		line += maxX.ToString("0.######", StudioDefaults.InternalNumberFormat);
		line += " ";
		line += maxY.ToString("0.######", StudioDefaults.InternalNumberFormat);
		line += " ";
		line += maxZ.ToString("0.######", StudioDefaults.InternalNumberFormat);
		theOutputFileStreamWriter.WriteLine(line);
	}

	public void WriteCDCommand()
	{
		string line = "";
		line = "$cd \".\"";
		theOutputFileStreamWriter.WriteLine(line);
	}

	public void WriteCDTextureCommand()
	{
		string line = "";
		line = "$cdtexture \".\"";
		theOutputFileStreamWriter.WriteLine(line);
	}

	public void WriteClipToTexturesCommand()
	{
		string line = "";
		line = "$cliptotextures";
		theOutputFileStreamWriter.WriteLine(line);
	}

	public void WriteControllerCommand()
	{
		string line = "";
		checked
		{
			if (theMdlFileData.theBoneControllers != null)
			{
				if (theMdlFileData.theBoneControllers.Count > 0)
				{
					theOutputFileStreamWriter.WriteLine();
				}
				int num = theMdlFileData.theBoneControllers.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					SourceMdlBoneController10 boneController = theMdlFileData.theBoneControllers[i];
					line = "$controller ";
					line = ((boneController.index != 4) ? (line + boneController.index.ToString(StudioDefaults.InternalNumberFormat)) : (line + "Mouth"));
					line += " \"";
					line += theMdlFileData.theBones[boneController.boneIndex].theName;
					line += "\" ";
					line += SourceModule10.GetControlText(boneController.type);
					line += " ";
					line += boneController.startAngleDegrees.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += boneController.endAngleDegrees.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	public void WriteExternalTexturesCommand()
	{
		string line = "";
		if (theMdlFileData.textureCount == 0)
		{
			theOutputFileStreamWriter.WriteLine();
			line = "$externaltextures";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteEyePositionCommand()
	{
		string line = "";
		double offsetX = Math.Round(theMdlFileData.eyePosition.y, 3);
		double offsetY = 0.0 - Math.Round(theMdlFileData.eyePosition.x, 3);
		double offsetZ = Math.Round(theMdlFileData.eyePosition.z, 3);
		if (offsetX != 0.0 || offsetY != 0.0 || offsetZ != 0.0)
		{
			line = "";
			theOutputFileStreamWriter.WriteLine(line);
			line = "$eyeposition ";
			line += offsetX.ToString("0.######", StudioDefaults.InternalNumberFormat);
			line += " ";
			line += offsetY.ToString("0.######", StudioDefaults.InternalNumberFormat);
			line += " ";
			line += offsetZ.ToString("0.######", StudioDefaults.InternalNumberFormat);
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteFlagsCommand()
	{
		string line = "";
		theOutputFileStreamWriter.WriteLine();
		line = "$flags ";
		line += theMdlFileData.flags.ToString(StudioDefaults.InternalNumberFormat);
		theOutputFileStreamWriter.WriteLine(line);
	}

	public void WriteHBoxCommands()
	{
		string line = "";
		checked
		{
			if (theMdlFileData.theHitboxes?.Count > 0)
			{
				theOutputFileStreamWriter.WriteLine();
				int num = theMdlFileData.theHitboxes.Count - 1;
				for (int j = 0; j <= num; j++)
				{
					SourceMdlHitbox10 aHitbox = theMdlFileData.theHitboxes[j];
					line = "$hbox ";
					line += aHitbox.groupIndex.ToString(StudioDefaults.InternalNumberFormat);
					line += " ";
					line += "\"";
					line += theMdlFileData.theBones[aHitbox.boneIndex].theName;
					line += "\"";
					line += " ";
					line += aHitbox.boundingBoxMin.x.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aHitbox.boundingBoxMin.y.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aHitbox.boundingBoxMin.z.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aHitbox.boundingBoxMax.x.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aHitbox.boundingBoxMax.y.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aHitbox.boundingBoxMax.z.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	public void WriteModelNameCommand()
	{
		string line = "";
		string modelPathFileName = theMdlFileData.theFileName + ".mdl";
		theOutputFileStreamWriter.WriteLine();
		if (Operators.CompareString(modelPathFileName, theMdlFileData.theModelName, TextCompare: false) != 0)
		{
			line = "// Stored modelname (without quotes): \"" + theMdlFileData.theModelName + "\"";
			theOutputFileStreamWriter.WriteLine(line);
		}
		line = "$modelname ";
		line += "\"";
		line += modelPathFileName;
		line += "\"";
		theOutputFileStreamWriter.WriteLine(line);
	}

	public void WriteSequenceGroupSizeCommand()
	{
		string line = "";
		long fileSize = 0L;
		long largestFileSize = 0L;
		long groupSize = 0L;
		double remainder = 0.0;
		if (theMdlFileData.theSequenceGroups is not { Count: > 1 })
		{
			return;
		}
		checked
		{
			int num = theMdlFileData.theSequenceGroups.Count - 1;
			for (int sequenceGroupIndex = 0; sequenceGroupIndex <= num; sequenceGroupIndex++)
			{
				fileSize = theMdlFileData.theSequenceGroupFileHeaders[sequenceGroupIndex].theActualFileSize;
				if (largestFileSize < fileSize)
				{
					largestFileSize = fileSize;
				}
			}
		}
		if (largestFileSize > 0)
		{
			groupSize = largestFileSize / 1024;
			remainder = largestFileSize % 1024;
			if (remainder > 0.0)
			{
				groupSize = checked(groupSize + 1);
			}
			theOutputFileStreamWriter.WriteLine();
			line = "$sequencegroupsize ";
			line += groupSize.ToString(StudioDefaults.InternalNumberFormat);
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteScaleCommand()
	{
		string line = "";
		line = "$scale 1.0";
		theOutputFileStreamWriter.WriteLine(line);
	}

	public void WriteSequenceCommands()
	{
		string line = "";
		if (theMdlFileData.theSequences == null || theMdlFileData.theSequences.Count <= 0)
		{
			return;
		}
		theOutputFileStreamWriter.WriteLine();
		checked
		{
			int num = theMdlFileData.theSequences.Count - 1;
			for (int sequenceGroupIndex = 0; sequenceGroupIndex <= num; sequenceGroupIndex++)
			{
				SourceMdlSequenceDesc10 aSequence = theMdlFileData.theSequences[sequenceGroupIndex];
				line = "$sequence ";
				line += "\"";
				line += aSequence.theName;
				line += "\"";
				line += " {";
				theOutputFileStreamWriter.WriteLine(line);
				{
					WriteSequenceOptions(aSequence);
				}
				line = "}";
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
	}

	public void WriteTexRenderMode()
	{
		if (theMdlFileData.theTextures == null || theMdlFileData.theTextures.Count <= 0)
		{
			return;
		}
		theOutputFileStreamWriter.WriteLine();
		foreach (SourceMdlTexture10 texture in theMdlFileData.theTextures)
		{
			if ((texture.flags & 1) > 0 && !texture.theFileName.ToLower().Contains("chrome"))
			{
				WriteTexRenderModeLine(texture.theFileName, "flatshade", lineIsCommented: true);
			}
			if ((texture.flags & 2) > 0 && !texture.theFileName.ToLower().Contains("chrome"))
			{
				WriteTexRenderModeLine(texture.theFileName, "chrome", lineIsCommented: false);
			}
			if ((texture.flags & 4) > 0)
			{
				WriteTexRenderModeLine(texture.theFileName, "fullbright", lineIsCommented: false);
			}
			if ((texture.flags & 8) > 0)
			{
				WriteTexRenderModeLine(texture.theFileName, "nomips", lineIsCommented: false);
			}
			if ((texture.flags & 0x10) > 0)
			{
				WriteTexRenderModeLine(texture.theFileName, "alpha", lineIsCommented: false);
			}
			if ((texture.flags & 0x20) > 0)
			{
				WriteTexRenderModeLine(texture.theFileName, "additive", lineIsCommented: false);
			}
			if ((texture.flags & 0x40) > 0)
			{
				WriteTexRenderModeLine(texture.theFileName, "masked", lineIsCommented: false);
			}
		}
	}

	public void WriteTextureGroupCommand()
	{
		string line = "";
		if (theMdlFileData.theSkinFamilies == null || theMdlFileData.theSkinFamilies.Count <= 0 || theMdlFileData.theTextures == null || theMdlFileData.theTextures.Count <= 0 || theMdlFileData.skinReferenceCount <= 0)
		{
			return;
		}
		List<List<short>> processedSkinFamilies = ((!StudioDefaults.DecompileQcOnlyChangedMaterialsInTextureGroupLinesIsChecked) ? theMdlFileData.theSkinFamilies : GetSkinFamiliesOfChangedMaterials(theMdlFileData.theSkinFamilies));
		List<List<string>> skinFamiliesOfTextureFileNames = new List<List<string>>(processedSkinFamilies.Count);
		int skinReferenceCount = processedSkinFamilies[0].Count;
		checked
		{
			int num = processedSkinFamilies.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				List<short> aSkinFamily = processedSkinFamilies[i];
				List<string> textureFileNames = new List<string>(skinReferenceCount);
				int num2 = skinReferenceCount - 1;
				for (int j = 0; j <= num2; j++)
				{
					SourceMdlTexture10 aTexture = theMdlFileData.theTextures[aSkinFamily[j]];
					textureFileNames.Add(aTexture.theFileName);
				}
				skinFamiliesOfTextureFileNames.Add(textureFileNames);
			}
			if (!StudioDefaults.DecompileQcOnlyChangedMaterialsInTextureGroupLinesIsChecked || skinFamiliesOfTextureFileNames.Count > 1)
			{
				theOutputFileStreamWriter.WriteLine();
				line = "$texturegroup \"skinfamilies\"";
				theOutputFileStreamWriter.WriteLine(line);
				line = "{";
				theOutputFileStreamWriter.WriteLine(line);
				List<string> skinFamilyLines = GetTextureGroupSkinFamilyLines(skinFamiliesOfTextureFileNames);
				int num3 = skinFamilyLines.Count - 1;
				for (int skinFamilyLineIndex = 0; skinFamilyLineIndex <= num3; skinFamilyLineIndex++)
				{
					theOutputFileStreamWriter.WriteLine(skinFamilyLines[skinFamilyLineIndex]);
				}
				line = "}";
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
	}

	private void WriteSequenceOptions(SourceMdlSequenceDesc10 aSequenceDesc)
	{
		string line = "";
		checked
		{
			int num = aSequenceDesc.blendCount - 1;
			for (int blendIndex = 0; blendIndex <= num; blendIndex++)
			{
				if (aSequenceDesc.blendCount == 1)
				{
					aSequenceDesc.theSmdRelativePathFileNames[blendIndex] = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(aSequenceDesc.theSmdRelativePathFileNames[blendIndex], theModelName, aSequenceDesc.theName, -1);
				}
				else
				{
					aSequenceDesc.theSmdRelativePathFileNames[blendIndex] = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(aSequenceDesc.theSmdRelativePathFileNames[blendIndex], theModelName, aSequenceDesc.theName, blendIndex);
				}
				line = "\t";
				line += "\"";
				line += FileManager.GetPathFileNameWithoutExtension(aSequenceDesc.theSmdRelativePathFileNames[blendIndex]);
				line += "\"";
				theOutputFileStreamWriter.WriteLine(line);
			}
			if (aSequenceDesc.activityId > 0)
			{
				string activityName = ((aSequenceDesc.activityId >= SourceModule10.activityMap.Length) ? ("ACT_" + aSequenceDesc.activityId.ToString(StudioDefaults.InternalNumberFormat)) : SourceModule10.activityMap[aSequenceDesc.activityId]);
				line = "\t";
				line += activityName;
				line += " ";
				line += aSequenceDesc.activityWeight.ToString(StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
			}
			int i = 0;
			do
			{
				if (aSequenceDesc.blendType[i] != 0)
				{
					line = "\t";
					line += "blend ";
					line += SourceModule10.GetControlText(aSequenceDesc.blendType[i]);
					line += " ";
					line += aSequenceDesc.blendStart[i].ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aSequenceDesc.blendEnd[i].ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
				i++;
			}
			while (i <= 1);
			if (aSequenceDesc.theEvents != null)
			{
				int num2 = aSequenceDesc.theEvents.Count - 1;
				for (int j = 0; j <= num2; j++)
				{
					int frameIndex = ((aSequenceDesc.frameCount > 1) ? aSequenceDesc.theEvents[j].frameIndex : 0);
					line = "\t";
					line += "{ ";
					line += "event ";
					line += aSequenceDesc.theEvents[j].eventIndex.ToString(StudioDefaults.InternalNumberFormat);
					line += " ";
					line += frameIndex.ToString(StudioDefaults.InternalNumberFormat);
					if (Operators.CompareString(aSequenceDesc.theEvents[j].theOptions, "", TextCompare: false) != 0)
					{
						line += " \"";
						line += aSequenceDesc.theEvents[j].theOptions;
						line += "\"";
					}
					line += " }";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
			line = "\t";
			line += "fps ";
			line += aSequenceDesc.fps.ToString("0.######", StudioDefaults.InternalNumberFormat);
			theOutputFileStreamWriter.WriteLine(line);
			if ((aSequenceDesc.flags & 1) > 0)
			{
				line = "\t";
				line += "loop";
				theOutputFileStreamWriter.WriteLine(line);
			}
			if (aSequenceDesc.motiontype > 0)
			{
				line = "\t";
				line += SourceModule10.GetMultipleControlText(aSequenceDesc.motiontype);
				theOutputFileStreamWriter.WriteLine(line);
			}
			if (aSequenceDesc.thePivots != null && aSequenceDesc.thePivots.Count > 0)
			{
				int num3 = aSequenceDesc.thePivots.Count - 1;
				for (int pivotIndex = 0; pivotIndex <= num3; pivotIndex++)
				{
					line = "\t";
					line += "pivot ";
					line += pivotIndex.ToString(StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aSequenceDesc.thePivots[0].pivotStart.ToString(StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aSequenceDesc.thePivots[0].pivotEnd.ToString(StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
			WriteSequenceNodeInfo(aSequenceDesc);
		}
	}

	private void WriteSequenceNodeInfo(SourceMdlSequenceDesc10 aSeqDesc)
	{
		string line = "";
		if (aSeqDesc.entryNodeIndex > 0)
		{
			if (aSeqDesc.entryNodeIndex == aSeqDesc.exitNodeIndex)
			{
				line = "\t";
				line += "node";
				line += " ";
				line += aSeqDesc.entryNodeIndex.ToString(StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
			}
			else if ((aSeqDesc.nodeFlags & 1) == 0)
			{
				line = "\t";
				line += "transition";
				line += " ";
				line += aSeqDesc.entryNodeIndex.ToString(StudioDefaults.InternalNumberFormat);
				line += " ";
				line += aSeqDesc.exitNodeIndex.ToString(StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
			}
			else
			{
				line = "\t";
				line += "rtransition";
				line += " ";
				line += aSeqDesc.entryNodeIndex.ToString(StudioDefaults.InternalNumberFormat);
				line += " ";
				line += aSeqDesc.exitNodeIndex.ToString(StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
	}

	private void WriteTexRenderModeLine(string textureFileName, string renderMode, bool lineIsCommented)
	{
		string line = "";
		if (lineIsCommented)
		{
			line = "//";
		}
		line += "$texrendermode ";
		line += "\"";
		line += textureFileName;
		line += "\"";
		line += " ";
		line += renderMode;
		theOutputFileStreamWriter.WriteLine(line);
	}
}

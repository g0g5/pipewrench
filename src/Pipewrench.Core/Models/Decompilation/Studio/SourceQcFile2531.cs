#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceQcFile2531 : SourceQcFile
{
	private StreamWriter theOutputFileStreamWriter;

	private SourceMdlFileData2531 theMdlFileData;

	private SourcePhyFileData thePhyFileData;

	private SourceVtxFileData107 theVtxFileData;

	private string theModelName;

	private string theOutputPath;

	private string theOutputFileNameWithoutExtension;

	public SourceQcFile2531(StreamWriter outputFileStream, string outputPathFileName, SourceMdlFileData2531 mdlFileData, SourceVtxFileData107 vtxFileData, SourcePhyFileData phyFileData, string modelName)
	{
		theOutputFileStreamWriter = outputFileStream;
		theMdlFileData = mdlFileData;
		thePhyFileData = phyFileData;
		theVtxFileData = vtxFileData;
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
		if (theMdlFileData.theAttachments == null)
		{
			return;
		}
		checked
		{
			line = "";
			theOutputFileStreamWriter.WriteLine(line);
			int num = theMdlFileData.theAttachments.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlAttachment2531 anAttachment = theMdlFileData.theAttachments[i];
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$attachment " : "$Attachment ");
				if (Operators.CompareString(anAttachment.theName, "", TextCompare: false) == 0)
				{
					line += i.ToString(StudioDefaults.InternalNumberFormat);
				}
				else
				{
					line += "\"";
					line += anAttachment.theName;
					line += "\"";
				}
				line += " \"";
				line += theMdlFileData.theBones[anAttachment.boneIndex].theName;
				line += "\"";
				line += " ";
				line += anAttachment.posX.ToString("0.######", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += anAttachment.posY.ToString("0.######", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += anAttachment.posZ.ToString("0.######", StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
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
		line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? (line + "$bbox ") : (line + "$BBox "));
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
				SourceMdlBodyPart2531 aBodyPart = theMdlFileData.theBodyParts[bodyPartIndex];
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$bodygroup " : "$BodyGroup ");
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
						SourceMdlModel2531 aBodyModel = aBodyPart.theModels[modelIndex];
						line = "\t";
						if (Operators.CompareString(aBodyModel.theName, "blank", TextCompare: false) == 0)
						{
							line += "blank";
						}
						else
						{
							aBodyModel.theSmdFileNames[0] = SourceFileNamesModule.CreateBodyGroupSmdFileName(aBodyModel.theSmdFileNames[0], bodyPartIndex, modelIndex, 0, theModelName, theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex].theName);
							line += "studio ";
							line += "\"";
							line += FileManager.GetPathFileNameWithoutExtension(aBodyModel.theSmdFileNames[0]);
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
		line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$cbox " : "$CBox ");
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

	public void WriteCdMaterialsCommand()
	{
		string line = "";
		checked
		{
			if (theMdlFileData.theTexturePaths != null)
			{
				line = "";
				theOutputFileStreamWriter.WriteLine(line);
				int num = theMdlFileData.theTexturePaths.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					string aTexturePath = theMdlFileData.theTexturePaths[i];
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$cdmaterials " : "$CDMaterials ");
					line += "\"";
					line += aTexturePath;
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	public void WriteControllerCommand()
	{
		if (theMdlFileData.theBoneControllers == null)
		{
			return;
		}
		checked
		{
			if (theMdlFileData.theBoneControllers.Count > 0)
			{
				theOutputFileStreamWriter.WriteLine();
			}
			string line = "";
			int num = theMdlFileData.theBoneControllers.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlBoneController2531 boneController = theMdlFileData.theBoneControllers[i];
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$controller " : "$Controller ");
				line = ((boneController.inputField != 4) ? (line + boneController.inputField.ToString(StudioDefaults.InternalNumberFormat)) : (line + "Mouth"));
				line += " \"";
				line += theMdlFileData.theBones[boneController.boneIndex].theName;
				line += "\" ";
				line += SourceModule2531.GetControlText(boneController.type);
				line += " ";
				line += boneController.startAngleDegrees.ToString("0.######", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += boneController.endAngleDegrees.ToString("0.######", StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
			}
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
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$eyeposition " : "$EyePosition ");
			line += offsetX.ToString("0.######", StudioDefaults.InternalNumberFormat);
			line += " ";
			line += offsetY.ToString("0.######", StudioDefaults.InternalNumberFormat);
			line += " ";
			line += offsetZ.ToString("0.######", StudioDefaults.InternalNumberFormat);
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteIllumPositionCommand()
	{
		double offsetX = Math.Round(theMdlFileData.illuminationPosition.y, 3);
		double offsetY = 0.0 - Math.Round(theMdlFileData.illuminationPosition.x, 3);
		double offsetZ = Math.Round(theMdlFileData.illuminationPosition.z, 3);
		string line = "";
		theOutputFileStreamWriter.WriteLine(line);
		line = "";
		line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? (line + "$illumposition ") : (line + "$IllumPosition "));
		line += offsetX.ToString("0.######", StudioDefaults.InternalNumberFormat);
		line += " ";
		line += offsetY.ToString("0.######", StudioDefaults.InternalNumberFormat);
		line += " ";
		line += offsetZ.ToString("0.######", StudioDefaults.InternalNumberFormat);
		theOutputFileStreamWriter.WriteLine(line);
	}

	public void WriteHBoxRelatedCommands()
	{
		string line = "";
		string commentTag = "";
		bool hitBoxWasAutoGenerated = false;
		bool skipBoneInBBoxCommandWasUsed = false;
		if (theMdlFileData.theHitboxSets.Count < 1)
		{
			return;
		}
		hitBoxWasAutoGenerated = (theMdlFileData.flags & 1) > 0;
		if (hitBoxWasAutoGenerated && !StudioDefaults.DecompileDebugInfoFilesIsChecked)
		{
			return;
		}
		theOutputFileStreamWriter.WriteLine();
		if (StudioDefaults.DecompileDebugInfoFilesIsChecked)
		{
			line = "// Hitbox info. Used for damage-based collision.";
			theOutputFileStreamWriter.WriteLine(line);
		}
		if (hitBoxWasAutoGenerated)
		{
			line = "// The hitbox info below was automatically generated when compiled because no hitbox info was provided.";
			theOutputFileStreamWriter.WriteLine(line);
			commentTag = "// ";
		}
		checked
		{
			int num = theMdlFileData.theHitboxSets.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlHitboxSet2531 aHitboxSet = theMdlFileData.theHitboxSets[i];
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$hboxset " : "$HBoxSet ");
				line += "\"";
				line += aHitboxSet.theName;
				line += "\"";
				theOutputFileStreamWriter.WriteLine(commentTag + line);
				if (aHitboxSet.theHitboxes != null)
				{
					WriteHBoxCommands(aHitboxSet.theHitboxes, commentTag, aHitboxSet.theName, ref skipBoneInBBoxCommandWasUsed);
				}
			}
		}
	}

	private void WriteHBoxCommands(List<SourceMdlHitbox2531> theHitboxes, string commentTag, string hitboxSetName, ref bool theSkipBoneInBBoxCommandWasUsed)
	{
		string line = "";
		checked
		{
			int num = theHitboxes.Count - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceMdlHitbox2531 aHitbox = theHitboxes[j];
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$hbox " : "$HBox ");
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
				theOutputFileStreamWriter.WriteLine(commentTag + line);
				if (!theSkipBoneInBBoxCommandWasUsed && (aHitbox.boundingBoxMin.x > 0.0 || aHitbox.boundingBoxMin.y > 0.0 || aHitbox.boundingBoxMin.z > 0.0 || aHitbox.boundingBoxMax.x < 0.0 || aHitbox.boundingBoxMax.y < 0.0 || aHitbox.boundingBoxMax.z < 0.0))
				{
					theSkipBoneInBBoxCommandWasUsed = true;
				}
			}
		}
	}

	public void WriteIncludeModelCommands()
	{
		string line = "";
		checked
		{
			if (theMdlFileData.theIncludeModels != null)
			{
				line = "";
				theOutputFileStreamWriter.WriteLine(line);
				int num = theMdlFileData.theIncludeModels.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					SourceMdlIncludeModel2531 anIncludeModel = theMdlFileData.theIncludeModels[i];
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$includemodel " : "$IncludeModel ");
					line += "\"";
					line = ((!anIncludeModel.theFileName.StartsWith("models/")) ? (line + anIncludeModel.theFileName) : (line + anIncludeModel.theFileName.Substring(7)));
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	public void WriteLodCommand()
	{
		string line = "";
		if (theVtxFileData == null || theMdlFileData.theBodyParts == null || theVtxFileData.theVtxBodyParts == null || theVtxFileData.theVtxBodyParts[0].theVtxModels == null || theVtxFileData.theVtxBodyParts[0].theVtxModels[0].theVtxModelLods == null)
		{
			return;
		}
		SortedList<double, List<LodQcInfo>> aLodList = new SortedList<double, List<LodQcInfo>>();
		checked
		{
			int num = theVtxFileData.theVtxBodyParts.Count - 1;
			for (int bodyPartIndex = 0; bodyPartIndex <= num; bodyPartIndex++)
			{
				SourceVtxBodyPart107 aBodyPart = theVtxFileData.theVtxBodyParts[bodyPartIndex];
				if (aBodyPart.theVtxModels == null)
				{
					continue;
				}
				int num2 = aBodyPart.theVtxModels.Count - 1;
				for (int modelIndex = 0; modelIndex <= num2; modelIndex++)
				{
					SourceVtxModel107 aVtxModel = aBodyPart.theVtxModels[modelIndex];
					if (aVtxModel.theVtxModelLods == null)
					{
						continue;
					}
					SourceMdlModel2531 aBodyModel = theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex];
					int num3 = theVtxFileData.lodCount - 1;
					for (int lodIndex = 1; lodIndex <= num3 && lodIndex < aVtxModel.theVtxModelLods.Count; lodIndex++)
					{
						double switchPoint = aVtxModel.theVtxModelLods[lodIndex].switchPoint;
						List<LodQcInfo> aLodQcInfoList;
						if (!aLodList.ContainsKey(switchPoint))
						{
							aLodQcInfoList = new List<LodQcInfo>();
							aLodList.Add(switchPoint, aLodQcInfoList);
						}
						else
						{
							aLodQcInfoList = aLodList[switchPoint];
						}
						aBodyModel.theSmdFileNames[0] = SourceFileNamesModule.CreateBodyGroupSmdFileName(aBodyModel.theSmdFileNames[0], bodyPartIndex, modelIndex, 0, theModelName, new string(theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex].name));
						aBodyModel.theSmdFileNames[lodIndex] = SourceFileNamesModule.CreateBodyGroupSmdFileName(aBodyModel.theSmdFileNames[lodIndex], bodyPartIndex, modelIndex, lodIndex, theModelName, new string(theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex].name));
						LodQcInfo aLodQcInfo = new LodQcInfo();
						aLodQcInfo.referenceFileName = aBodyModel.theSmdFileNames[0];
						aLodQcInfo.lodFileName = aBodyModel.theSmdFileNames[lodIndex];
						aLodQcInfoList.Add(aLodQcInfo);
					}
				}
			}
			line = "";
			theOutputFileStreamWriter.WriteLine(line);
			List<LodQcInfo> lodQcInfoListOfShadowLod = null;
			int num4 = aLodList.Count - 1;
			for (int lodListIndex = 0; lodListIndex <= num4; lodListIndex++)
			{
				double switchPoint = aLodList.Keys[lodListIndex];
				if (switchPoint == -1.0)
				{
					lodQcInfoListOfShadowLod = aLodList.Values[lodListIndex];
					continue;
				}
				List<LodQcInfo> aLodQcInfoList = aLodList.Values[lodListIndex];
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$lod " : "$LOD ");
				line += switchPoint.ToString("0.######", StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
				line = "{";
				theOutputFileStreamWriter.WriteLine(line);
				int num5 = aLodQcInfoList.Count - 1;
				for (int i = 0; i <= num5; i++)
				{
					LodQcInfo aLodQcInfo = aLodQcInfoList[i];
					line = "\t";
					line += "replacemodel ";
					line += "\"";
					line += aLodQcInfo.referenceFileName;
					line += "\" \"";
					line += aLodQcInfo.lodFileName;
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
				line = "}";
				theOutputFileStreamWriter.WriteLine(line);
			}
			if (lodQcInfoListOfShadowLod != null)
			{
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$shadowlod" : "$ShadowLOD");
				theOutputFileStreamWriter.WriteLine(line);
				line = "{";
				theOutputFileStreamWriter.WriteLine(line);
				int num6 = lodQcInfoListOfShadowLod.Count - 1;
				for (int j = 0; j <= num6; j++)
				{
					LodQcInfo aLodQcInfo = lodQcInfoListOfShadowLod[j];
					line = "\t";
					line += "replacemodel ";
					line += "\"";
					line += aLodQcInfo.referenceFileName;
					line += "\" \"";
					line += aLodQcInfo.lodFileName;
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
				line = "}";
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
	}

	public void WriteModelNameCommand()
	{
		string line = "";
		string modelPathFileName = theMdlFileData.theModelName;
		theOutputFileStreamWriter.WriteLine();
		line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$modelname " : "$ModelName ");
		line += "\"";
		line += modelPathFileName;
		line += "\"";
		theOutputFileStreamWriter.WriteLine(line);
	}

	public void WriteSequenceCommands()
	{
		string line = "";
		checked
		{
			if (theMdlFileData.theSequences != null && theMdlFileData.theSequences.Count > 0)
			{
				theOutputFileStreamWriter.WriteLine();
				int num = theMdlFileData.theSequences.Count - 1;
				for (int sequenceIndex = 0; sequenceIndex <= num; sequenceIndex++)
				{
					SourceMdlSequenceDesc2531 aSequence = theMdlFileData.theSequences[sequenceIndex];
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$sequence " : "$Sequence ");
					line += "\"";
					line += aSequence.theName;
					line += "\"";
					line += " {";
					theOutputFileStreamWriter.WriteLine(line);
					WriteSequenceOptions(aSequence);
					line = "}";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	public void WriteStaticPropCommand()
	{
		string line = "";
		if ((theMdlFileData.flags & 0x10) > 0)
		{
			theOutputFileStreamWriter.WriteLine();
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$staticprop" : "$StaticProp");
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteSurfacePropCommand()
	{
		string line = "";
		if (Operators.CompareString(theMdlFileData.theSurfacePropName, "", TextCompare: false) != 0)
		{
			line = "";
			theOutputFileStreamWriter.WriteLine(line);
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$surfaceprop " : "$SurfaceProp ");
			line += "\"";
			line += theMdlFileData.theSurfacePropName;
			line += "\"";
			theOutputFileStreamWriter.WriteLine(line);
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
					SourceMdlTexture2531 aTexture = theMdlFileData.theTextures[aSkinFamily[j]];
					textureFileNames.Add(aTexture.theFileName);
				}
				skinFamiliesOfTextureFileNames.Add(textureFileNames);
			}
			if (!StudioDefaults.DecompileQcOnlyChangedMaterialsInTextureGroupLinesIsChecked || skinFamiliesOfTextureFileNames.Count > 1)
			{
				theOutputFileStreamWriter.WriteLine();
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$texturegroup \"skinfamilies\"" : "$TextureGroup \"skinfamilies\"");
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

	public void WriteCollisionModelOrCollisionJointsCommand()
	{
		string line = "";
		if (thePhyFileData != null && thePhyFileData.solidCount > 0)
		{
			theOutputFileStreamWriter.WriteLine(line);
			if (thePhyFileData.theSourcePhyCollisionDatas.Count == 1)
			{
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$collisionmodel " : "$CollisionModel ");
			}
			else
			{
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$collisionjoints " : "$CollisionJoints ");
			}
			line += "\"";
			thePhyFileData.thePhysicsMeshSmdFileName = SourceFileNamesModule.CreatePhysicsSmdFileName(thePhyFileData.thePhysicsMeshSmdFileName, theModelName);
			line += thePhyFileData.thePhysicsMeshSmdFileName;
			line += "\"";
			theOutputFileStreamWriter.WriteLine(line);
			line = "{";
			theOutputFileStreamWriter.WriteLine(line);
			WriteCollisionModelOrCollisionJointsOptions();
			line = "}";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	private void WriteCollisionModelOrCollisionJointsOptions()
	{
		string line = "";
		line = "\t";
		line += "$mass ";
		line += thePhyFileData.theSourcePhyEditParamsSection.totalMass.ToString("0.######", StudioDefaults.InternalNumberFormat);
		theOutputFileStreamWriter.WriteLine(line);
		line = "\t";
		line += "$inertia ";
		line += thePhyFileData.theSourcePhyPhysCollisionModelMostUsedValues.theInertia.ToString("0.######", StudioDefaults.InternalNumberFormat);
		theOutputFileStreamWriter.WriteLine(line);
		line = "\t";
		line += "$damping ";
		line += thePhyFileData.theSourcePhyPhysCollisionModelMostUsedValues.theDamping.ToString("0.######", StudioDefaults.InternalNumberFormat);
		theOutputFileStreamWriter.WriteLine(line);
		line = "\t";
		line += "$rotdamping ";
		line += thePhyFileData.theSourcePhyPhysCollisionModelMostUsedValues.theRotDamping.ToString("0.######", StudioDefaults.InternalNumberFormat);
		theOutputFileStreamWriter.WriteLine(line);
		if (Operators.CompareString(thePhyFileData.theSourcePhyEditParamsSection.rootName, "", TextCompare: false) != 0)
		{
			line = "\t";
			line += "$rootbone \"";
			line += thePhyFileData.theSourcePhyEditParamsSection.rootName;
			line += "\"";
			theOutputFileStreamWriter.WriteLine(line);
		}
		if (Operators.CompareString(thePhyFileData.theSourcePhyEditParamsSection.concave, "1", TextCompare: false) == 0)
		{
			line = "\t";
			line += "$concave";
			theOutputFileStreamWriter.WriteLine(line);
			line = "\t";
			line += "$maxconvexpieces ";
			line += thePhyFileData.theSourcePhyMaxConvexPieces;
			theOutputFileStreamWriter.WriteLine(line);
		}
		if (thePhyFileData.theSourcePhyCollisionDatas.Count > 1)
		{
			foreach (SourcePhyCollisionData collisionData in thePhyFileData.theSourcePhyCollisionDatas)
			{
				if (collisionData.theConvexMeshes.Count > 1)
				{
					line = "\t";
					line += "$concaveperjoint";
					theOutputFileStreamWriter.WriteLine(line);
					break;
				}
			}
		}
		checked
		{
			int num = thePhyFileData.theSourcePhyPhysCollisionModels.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourcePhyPhysCollisionModel aSourcePhysCollisionModel = thePhyFileData.theSourcePhyPhysCollisionModels[i];
				line = "";
				theOutputFileStreamWriter.WriteLine(line);
				if (aSourcePhysCollisionModel.theMassBiasIsValid)
				{
					line = "\t";
					line += "$jointmassbias \"";
					line += aSourcePhysCollisionModel.theName;
					line += "\" ";
					line += aSourcePhysCollisionModel.theMassBias.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
				if (aSourcePhysCollisionModel.theDamping != thePhyFileData.theSourcePhyPhysCollisionModelMostUsedValues.theDamping)
				{
					line = "\t";
					line += "$jointdamping \"";
					line += aSourcePhysCollisionModel.theName;
					line += "\" ";
					line += aSourcePhysCollisionModel.theDamping.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
				if (aSourcePhysCollisionModel.theInertia != thePhyFileData.theSourcePhyPhysCollisionModelMostUsedValues.theInertia)
				{
					line = "\t";
					line += "$jointinertia \"";
					line += aSourcePhysCollisionModel.theName;
					line += "\" ";
					line += aSourcePhysCollisionModel.theInertia.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
				if (aSourcePhysCollisionModel.theRotDamping != thePhyFileData.theSourcePhyPhysCollisionModelMostUsedValues.theRotDamping)
				{
					line = "\t";
					line += "$jointrotdamping \"";
					line += aSourcePhysCollisionModel.theName;
					line += "\" ";
					line += aSourcePhysCollisionModel.theRotDamping.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
				if (thePhyFileData.theSourcePhyRagdollConstraintDescs.ContainsKey(aSourcePhysCollisionModel.theIndex))
				{
					SourcePhyRagdollConstraint aConstraint = thePhyFileData.theSourcePhyRagdollConstraintDescs[aSourcePhysCollisionModel.theIndex];
					line = "\t";
					line += "$jointconstrain \"";
					line += aSourcePhysCollisionModel.theName;
					line += "\" x limit ";
					line += aConstraint.theXMin.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aConstraint.theXMax.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aConstraint.theXFriction.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "$jointconstrain \"";
					line += aSourcePhysCollisionModel.theName;
					line += "\" y limit ";
					line += aConstraint.theYMin.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aConstraint.theYMax.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aConstraint.theYFriction.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "$jointconstrain \"";
					line += aSourcePhysCollisionModel.theName;
					line += "\" z limit ";
					line += aConstraint.theZMin.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aConstraint.theZMax.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aConstraint.theZFriction.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
			if (!thePhyFileData.theSourcePhySelfCollides)
			{
				line = "\t";
				line += "$noselfcollisions";
				theOutputFileStreamWriter.WriteLine(line);
				return;
			}
			foreach (SourcePhyCollisionPair aSourcePhyCollisionPair in thePhyFileData.theSourcePhyCollisionPairs)
			{
				line = "\t";
				line += "$jointcollide";
				line += " ";
				line += "\"";
				line += thePhyFileData.theSourcePhyPhysCollisionModels[aSourcePhyCollisionPair.obj0].theName;
				line += "\"";
				line += " ";
				line += "\"";
				line += thePhyFileData.theSourcePhyPhysCollisionModels[aSourcePhyCollisionPair.obj1].theName;
				line += "\"";
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
	}

	public void WriteCollisionTextCommand()
	{
		string line = "";
		{
			if (thePhyFileData != null && thePhyFileData.theSourcePhyCollisionText != null && thePhyFileData.theSourcePhyCollisionText.Length > 0)
			{
				line = "";
				theOutputFileStreamWriter.WriteLine(line);
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$collisiontext" : "$CollisionText");
				theOutputFileStreamWriter.WriteLine(line);
				line = "{";
				theOutputFileStreamWriter.WriteLine(line);
				WriteTextLines(thePhyFileData.theSourcePhyCollisionText, 1);
				line = "}";
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
	}

	private void WriteTextLines(string text, int indentCount)
	{
		string line = "";
		string indentText = "";
		int num = indentCount;
		checked
		{
			for (int j = 1; j <= num; j++)
			{
				indentText += "\t";
			}
			int startIndex = 0;
			int lineQuoteCount = 0;
			int num2 = text.Length - 1;
			for (int i = 0; i <= num2; i++)
			{
				char textChar = text[i];
				if (Operators.CompareString(Conversions.ToString(textChar), "{", TextCompare: false) == 0)
				{
					if (i > startIndex)
					{
						line = indentText;
						line += text.Substring(startIndex, i - startIndex);
						theOutputFileStreamWriter.WriteLine(line);
					}
					line = indentText;
					line += "{";
					theOutputFileStreamWriter.WriteLine(line);
					indentCount++;
					indentText = "";
					int num3 = indentCount;
					for (int k = 1; k <= num3; k++)
					{
						indentText += "\t";
					}
					startIndex = i + 1;
					lineQuoteCount = 0;
				}
				else if (Operators.CompareString(Conversions.ToString(textChar), "}", TextCompare: false) == 0)
				{
					if (i > startIndex)
					{
						string beforeCloseBraceText = text.Substring(startIndex, i - startIndex).Trim();
						if (Operators.CompareString(beforeCloseBraceText, "", TextCompare: false) != 0)
						{
							line = indentText;
							line += beforeCloseBraceText;
							theOutputFileStreamWriter.WriteLine(line);
						}
					}
					indentCount--;
					indentText = "";
					int num4 = indentCount;
					for (int l = 1; l <= num4; l++)
					{
						indentText += "\t";
					}
					line = indentText;
					line += "}";
					theOutputFileStreamWriter.WriteLine(line);
					startIndex = i + 1;
					lineQuoteCount = 0;
				}
				else if (Operators.CompareString(Conversions.ToString(textChar), "\"", TextCompare: false) == 0)
				{
					lineQuoteCount++;
					if (lineQuoteCount == 4)
					{
						if (i > startIndex)
						{
							line = indentText;
							line += text.Substring(startIndex, i - startIndex + 1).Trim();
							theOutputFileStreamWriter.WriteLine(line);
						}
						startIndex = i + 1;
						lineQuoteCount = 0;
					}
				}
				else if (Operators.CompareString(Conversions.ToString(textChar), "\n", TextCompare: false) == 0)
				{
					startIndex = i + 1;
					lineQuoteCount = 0;
				}
			}
		}
	}

	private void WriteSequenceOptions(SourceMdlSequenceDesc2531 aSequenceDesc)
	{
		string line = "";
		checked
		{
			int num = aSequenceDesc.blendCount - 1;
			int anAnimDescIndex;
			for (int blendIndex = 0; blendIndex <= num; blendIndex++)
			{
				anAnimDescIndex = aSequenceDesc.anim[blendIndex][0];
				if (anAnimDescIndex >= theMdlFileData.theAnimationDescs.Count)
				{
					anAnimDescIndex = theMdlFileData.theAnimationDescs.Count - 1;
				}
				SourceMdlAnimationDesc2531 anAnimationDesc = theMdlFileData.theAnimationDescs[anAnimDescIndex];
				anAnimationDesc.theSmdRelativePathFileName = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(anAnimationDesc.theSmdRelativePathFileName, theModelName, anAnimationDesc.theName);
				line = "\t";
				line += "\"";
				line += anAnimationDesc.theSmdRelativePathFileName;
				line += "\"";
				theOutputFileStreamWriter.WriteLine(line);
			}
			if (!string.IsNullOrEmpty(aSequenceDesc.theActivityName))
			{
				line = "\t";
				line += "activity ";
				line += "\"";
				line += aSequenceDesc.theActivityName;
				line += "\"";
				line += " ";
				line += aSequenceDesc.activityWeight.ToString(StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
			}
			line = "\t";
			line += "fps ";
			anAnimDescIndex = aSequenceDesc.anim[0][0];
			if (anAnimDescIndex >= theMdlFileData.theAnimationDescs.Count)
			{
				anAnimDescIndex = theMdlFileData.theAnimationDescs.Count - 1;
			}
			line += theMdlFileData.theAnimationDescs[anAnimDescIndex].fps.ToString("0.######", StudioDefaults.InternalNumberFormat);
			theOutputFileStreamWriter.WriteLine(line);
		}
	}
}

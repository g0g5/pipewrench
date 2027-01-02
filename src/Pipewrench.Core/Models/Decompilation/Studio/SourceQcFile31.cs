#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceQcFile31 : SourceQcFile
{
	public delegate void WriteGroupDelegate();

	private StreamWriter theOutputFileStreamWriter;

	private SourceMdlFileData31 theMdlFileData;

	private SourcePhyFileData thePhyFileData;

	private SourceVtxFileData06 theVtxFileData;

	private string theModelName;

	private string theOutputPath;

	private string theOutputFileNameWithoutExtension;

	public SourceQcFile31(StreamWriter outputFileStream, string outputPathFileName, SourceMdlFileData31 mdlFileData, SourceVtxFileData06 vtxFileData, SourcePhyFileData phyFileData, string modelName)
	{
		theOutputFileStreamWriter = outputFileStream;
		theMdlFileData = mdlFileData;
		thePhyFileData = phyFileData;
		theVtxFileData = vtxFileData;
		theModelName = modelName;
		theOutputPath = FileManager.GetPath(outputPathFileName);
		theOutputFileNameWithoutExtension = Path.GetFileNameWithoutExtension(outputPathFileName);
	}

	public void WriteGroup(string qciGroupName, WriteGroupDelegate writeGroupAction, bool includeLineIsCommented, bool includeLineIsIndented)
	{
		writeGroupAction();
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

	public void WriteIncludeMainQcLine()
	{
		string line = "";
		theOutputFileStreamWriter.WriteLine();
		line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? (line + "$include ") : (line + "$Include "));
		line += "\"";
		line += "decompiled.qci";
		line += "\"";
		theOutputFileStreamWriter.WriteLine(line);
	}

	public void WriteHeaderComment()
	{
		Common.WriteHeaderComment(theOutputFileStreamWriter);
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

	public void WriteBodyGroupCommand()
	{
		string line = "";
		if (theMdlFileData.theBodyParts == null || theMdlFileData.theBodyParts.Count <= 0)
		{
			return;
		}
		line = "";
		theOutputFileStreamWriter.WriteLine(line);
		checked
		{
			int num = theMdlFileData.theBodyParts.Count - 1;
			for (int bodyPartIndex = 0; bodyPartIndex <= num; bodyPartIndex++)
			{
				SourceMdlBodyPart31 aBodyPart = theMdlFileData.theBodyParts[bodyPartIndex];
				SourceVtxBodyPart06 aVtxBodyPart = ((theVtxFileData == null || theVtxFileData.theVtxBodyParts == null || theVtxFileData.theVtxBodyParts.Count <= 0) ? null : theVtxFileData.theVtxBodyParts[bodyPartIndex]);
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
						SourceMdlModel31 aBodyModel = aBodyPart.theModels[modelIndex];
						SourceVtxModel06 aVtxModel = ((aVtxBodyPart == null || aVtxBodyPart.theVtxModels == null || aVtxBodyPart.theVtxModels.Count <= 0) ? null : aVtxBodyPart.theVtxModels[modelIndex]);
						line = "\t";
						if (aBodyModel.name[0] == '\0' && aVtxModel != null && aVtxModel.theVtxModelLods[0].theVtxMeshes == null)
						{
							line += "blank";
						}
						else
						{
							aBodyModel.theSmdFileNames[0] = SourceFileNamesModule.CreateBodyGroupSmdFileName(aBodyModel.theSmdFileNames[0], bodyPartIndex, modelIndex, 0, theModelName, new string(aBodyModel.name));
							line += "studio ";
							line += "\"";
							line += aBodyModel.theSmdFileNames[0];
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

	public void WriteGroupLod()
	{
		WriteLodCommand();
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
					SourceMdlTexture31 aTexture = theMdlFileData.theTextures[aSkinFamily[j]];
					textureFileNames.Add(aTexture.thePathFileName);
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

	public void WriteTextureFileNameComments()
	{
		checked
		{
			if (theMdlFileData.theTextures != null)
			{
				string line = "";
				theOutputFileStreamWriter.WriteLine(line);
				line = "// This list shows the VMT file names used in the SMD files.";
				theOutputFileStreamWriter.WriteLine(line);
				int num = theMdlFileData.theTextures.Count - 1;
				for (int j = 0; j <= num; j++)
				{
					SourceMdlTexture31 aTexture = theMdlFileData.theTextures[j];
					line = "// \"";
					line += aTexture.thePathFileName;
					line += ".vmt\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	public void WriteGroupBox()
	{
		WriteCBoxCommand();
		WriteBBoxCommand();
		if (theMdlFileData.version >= 27 && theMdlFileData.version <= 30)
		{
			WriteHBoxRelatedCommands_MDL27to30();
		}
		else
		{
			WriteHBoxRelatedCommands();
		}
	}

	public void WriteGroupAnimation()
	{
		{
			WriteAnimationOrDeclareAnimationCommand();
		}
		{
			WriteSequenceOrDeclareSequenceCommand();
		}
	}

	public void WriteGroupCollision()
	{
		WriteCollisionModelOrCollisionJointsCommand();
	}

	private void WriteLodCommand()
	{
		string line = "";
		if (theVtxFileData == null || theMdlFileData.theBodyParts == null || theVtxFileData.theVtxBodyParts == null || theVtxFileData.theVtxBodyParts[0].theVtxModels == null || theVtxFileData.theVtxBodyParts[0].theVtxModels[0].theVtxModelLods == null || theVtxFileData.lodCount <= 1)
		{
			return;
		}
		SortedList<double, List<LodQcInfo>> aLodList = new SortedList<double, List<LodQcInfo>>();
		SortedList<double, bool> aLodListOfFacialFlags = new SortedList<double, bool>();
		checked
		{
			int num = theVtxFileData.theVtxBodyParts.Count - 1;
			int lodIndex;
			for (int bodyPartIndex = 0; bodyPartIndex <= num; bodyPartIndex++)
			{
				SourceVtxBodyPart06 aBodyPart = theVtxFileData.theVtxBodyParts[bodyPartIndex];
				if (aBodyPart.theVtxModels == null)
				{
					continue;
				}
				int num2 = aBodyPart.theVtxModels.Count - 1;
				for (int modelIndex = 0; modelIndex <= num2; modelIndex++)
				{
					SourceVtxModel06 aVtxModel = aBodyPart.theVtxModels[modelIndex];
					if (aVtxModel.theVtxModelLods == null)
					{
						continue;
					}
					SourceMdlModel31 aBodyModel = theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex];
					if (aBodyModel.name[0] == '\0' && aVtxModel.theVtxModelLods[0].theVtxMeshes == null)
					{
						continue;
					}
					int num3 = theVtxFileData.lodCount - 1;
					for (lodIndex = 1; lodIndex <= num3 && lodIndex < aVtxModel.theVtxModelLods.Count; lodIndex++)
					{
						double switchPoint = aVtxModel.theVtxModelLods[lodIndex].switchPoint;
						List<LodQcInfo> aLodQcInfoList;
						if (!aLodList.ContainsKey(switchPoint))
						{
							aLodQcInfoList = new List<LodQcInfo>();
							aLodList.Add(switchPoint, aLodQcInfoList);
							aLodListOfFacialFlags.Add(switchPoint, aVtxModel.theVtxModelLods[lodIndex].theVtxModelLodUsesFacial);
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
			lodIndex = 0;
			int num4 = aLodList.Count - 1;
			for (int lodListIndex = 0; lodListIndex <= num4; lodListIndex++)
			{
				double switchPoint = aLodList.Keys[lodListIndex];
				if (switchPoint == -1.0)
				{
					lodQcInfoListOfShadowLod = aLodList.Values[lodListIndex];
					continue;
				}
				lodIndex++;
				List<LodQcInfo> aLodQcInfoList = aLodList.Values[lodListIndex];
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$lod " : "$LOD ");
				line += switchPoint.ToString("0.######", StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
				line = "{";
				theOutputFileStreamWriter.WriteLine(line);
				WriteLodOptions(lodIndex, aLodListOfFacialFlags.Values[lodListIndex], aLodQcInfoList);
				line = "}";
				theOutputFileStreamWriter.WriteLine(line);
			}
			lodIndex = aLodList.Count - 1;
			if (lodQcInfoListOfShadowLod != null)
			{
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$shadowlod" : "$ShadowLOD");
				theOutputFileStreamWriter.WriteLine(line);
				line = "{";
				theOutputFileStreamWriter.WriteLine(line);
				WriteLodOptions(lodIndex, lodUsesFacial: false, lodQcInfoListOfShadowLod);
				line = "}";
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
	}

	private void WriteLodOptions(int lodIndex, bool lodUsesFacial, List<LodQcInfo> aLodQcInfoList)
	{
		string line = "";
		checked
		{
			int num = aLodQcInfoList.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				LodQcInfo aLodQcInfo = aLodQcInfoList[i];
				if (Operators.CompareString(aLodQcInfo.lodFileName, "", TextCompare: false) == 0)
				{
					line = "\t";
					line += "removemodel ";
					line += "\"";
					line += aLodQcInfo.referenceFileName;
					line += "\"";
				}
				else
				{
					line = "\t";
					line += "replacemodel ";
					line += "\"";
					line += aLodQcInfo.referenceFileName;
					line += "\" \"";
					line += aLodQcInfo.lodFileName;
					line += "\"";
				}
				theOutputFileStreamWriter.WriteLine(line);
			}
			foreach (SourceMdlBone31 aBone in theMdlFileData.theBones)
			{
				if (aBone.parentBoneIndex >= 0 && ((lodIndex == 1 && (aBone.flags & 0x800) == 0) || (lodIndex == 2 && (aBone.flags & 0x1000) == 0) || (lodIndex == 3 && (aBone.flags & 0x2000) == 0) || (lodIndex == 4 && (aBone.flags & 0x4000) == 0) || (lodIndex == 5 && (aBone.flags & 0x8000) == 0) || (lodIndex == 6 && (aBone.flags & 0x10000) == 0) || (lodIndex == 7 && (aBone.flags & 0x20000) == 0)))
				{
					line = "\t";
					line += "replacebone ";
					line += "\"";
					line += aBone.theName;
					line += "\" \"";
					line += theMdlFileData.theBones[aBone.parentBoneIndex].theName;
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
			line = "\t";
			if (lodUsesFacial)
			{
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? (line + "facial") : (line + "Facial"));
			}
			else
			{
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? (line + "nofacial") : (line + "NoFacial"));
			}
			theOutputFileStreamWriter.WriteLine(line);
			if ((theMdlFileData.flags & 0x100) > 0)
			{
				theOutputFileStreamWriter.WriteLine();
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "use_shadowlod_materials" : "Use_ShadowLOD_Materials");
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
	}

	private void WriteCBoxCommand()
	{
		string line = "";
		line = "";
		theOutputFileStreamWriter.WriteLine(line);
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

	private void WriteBBoxCommand()
	{
		string line = "";
		line = "";
		theOutputFileStreamWriter.WriteLine(line);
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

	private void WriteHBoxRelatedCommands_MDL27to30()
	{
		string line = "";
		string commentTag = "";
		bool hitBoxWasAutoGenerated = false;
		bool skipBoneInBBoxCommandWasUsed = false;
		if (theMdlFileData.theHitboxes_MDL27to30 == null || theMdlFileData.theHitboxes_MDL27to30.Count < 1)
		{
			return;
		}
		hitBoxWasAutoGenerated = (theMdlFileData.flags & 1) > 0;
		if (!hitBoxWasAutoGenerated || StudioDefaults.DecompileDebugInfoFilesIsChecked)
		{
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
			WriteHBoxCommands_MDL27to30(theMdlFileData.theHitboxes_MDL27to30, commentTag, ref skipBoneInBBoxCommandWasUsed);
			if (skipBoneInBBoxCommandWasUsed)
			{
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$skipboneinbbox" : "$SkipBoneInBBox");
				theOutputFileStreamWriter.WriteLine(commentTag + line);
			}
		}
	}

	private void WriteHBoxCommands_MDL27to30(List<SourceMdlHitbox31> theHitboxes, string commentTag, ref bool theSkipBoneInBBoxCommandWasUsed)
	{
		string line = "";
		checked
		{
			int num = theHitboxes.Count - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceMdlHitbox31 aHitbox = theHitboxes[j];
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

	private void WriteHBoxRelatedCommands()
	{
		string line = "";
		string commentTag = "";
		bool hitBoxWasAutoGenerated = false;
		bool skipBoneInBBoxCommandWasUsed = false;
		if (theMdlFileData.theHitboxSets == null || theMdlFileData.theHitboxSets.Count < 1)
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
				SourceMdlHitboxSet31 aHitboxSet = theMdlFileData.theHitboxSets[i];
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
			if (skipBoneInBBoxCommandWasUsed)
			{
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$skipboneinbbox" : "$SkipBoneInBBox");
				theOutputFileStreamWriter.WriteLine(commentTag + line);
			}
		}
	}

	private void WriteHBoxCommands(List<SourceMdlHitbox31> theHitboxes, string commentTag, string hitboxSetName, ref bool theSkipBoneInBBoxCommandWasUsed)
	{
		string line = "";
		checked
		{
			int num = theHitboxes.Count - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceMdlHitbox31 aHitbox = theHitboxes[j];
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

	private void WriteAnimationOrDeclareAnimationCommand()
	{
		if (theMdlFileData.theAnimationDescs == null)
		{
			return;
		}
		checked
		{
			int num = theMdlFileData.theAnimationDescs.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlAnimationDesc31 anAnimationDesc = theMdlFileData.theAnimationDescs[i];
				if (Operators.CompareString(Conversions.ToString(anAnimationDesc.theName[0]), "@", TextCompare: false) != 0)
				{
					WriteAnimationLine(anAnimationDesc);
				}
			}
		}
	}

	private void WriteAnimationLine(SourceMdlAnimationDesc31 anAnimationDesc)
	{
		string line = "";
		theOutputFileStreamWriter.WriteLine();
		if ((anAnimationDesc.flags & 0x800) > 0)
		{
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$declareanimation" : "$DeclareAnimation");
			line += " \"";
			line += anAnimationDesc.theName;
			line += "\"";
			theOutputFileStreamWriter.WriteLine(line);
			return;
		}
		line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$animation" : "$Animation");
		anAnimationDesc.theSmdRelativePathFileName = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(anAnimationDesc.theSmdRelativePathFileName, theModelName, anAnimationDesc.theName);
		line += " \"";
		line += anAnimationDesc.theName;
		line += "\" \"";
		line += anAnimationDesc.theSmdRelativePathFileName;
		line += "\"";
		line += " {";
		theOutputFileStreamWriter.WriteLine(line);
		WriteAnimationOptions(null, anAnimationDesc, null);
		line = "}";
		theOutputFileStreamWriter.WriteLine(line);
	}

	private void WriteAnimationOptions(SourceMdlSequenceDesc31 aSequenceDesc, SourceMdlAnimationDesc31 anAnimationDesc, SourceMdlAnimationDesc31 impliedAnimDesc)
	{
		string line = "";
		line = "\t";
		line += "fps ";
		line += anAnimationDesc.fps.ToString("0.######", StudioDefaults.InternalNumberFormat);
		theOutputFileStreamWriter.WriteLine(line);
		if (aSequenceDesc == null)
		{
			if ((anAnimationDesc.flags & 1) > 0)
			{
				line = "\t";
				line += "loop";
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
		else if ((aSequenceDesc.flags & 1) > 0)
		{
			line = "\t";
			line += "loop";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	private void WriteSequenceOrDeclareSequenceCommand()
	{
		checked
		{
			if (theMdlFileData.theSequenceDescs != null)
			{
				int num = theMdlFileData.theSequenceDescs.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					SourceMdlSequenceDesc31 aSequenceDesc = theMdlFileData.theSequenceDescs[i];
				}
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
		if (thePhyFileData.theSourcePhyEditParamsSection.jointMergeMap != null && thePhyFileData.theSourcePhyEditParamsSection.jointMergeMap.Count > 0)
		{
			foreach (string jointMergeKey in thePhyFileData.theSourcePhyEditParamsSection.jointMergeMap.Keys)
			{
				foreach (string jointMergeValue in thePhyFileData.theSourcePhyEditParamsSection.jointMergeMap[jointMergeKey])
				{
					line = "\t";
					line += "$jointmerge \"";
					line += jointMergeKey;
					line += "\" \"";
					line += jointMergeValue;
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
		if (Operators.CompareString(thePhyFileData.theSourcePhyEditParamsSection.concave, "1", TextCompare: false) == 0)
		{
			line = "\t";
			line += "$concave";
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
}

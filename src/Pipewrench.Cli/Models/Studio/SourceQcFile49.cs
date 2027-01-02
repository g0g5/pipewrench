#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceQcFile49 : SourceQcFile
{
	public delegate void WriteGroupDelegate();

	private StreamWriter theOutputFileStreamWriter;

	private SourceMdlFileData49 theMdlFileData;

	private SourcePhyFileData thePhyFileData;

	private SourceVtxFileData07 theVtxFileData;

	private string theModelName;

	private string theOutputPath;

	private string theOutputFileNameWithoutExtension;

	private SourceMdlBodyPart theBodyPartForFlexWriting;

	public SourceQcFile49(StreamWriter outputFileStream, string outputPathFileName, SourceMdlFileData49 mdlFileData, SourceVtxFileData07 vtxFileData, SourcePhyFileData phyFileData, string modelName)
	{
		theOutputFileStreamWriter = outputFileStream;
		theMdlFileData = mdlFileData;
		thePhyFileData = phyFileData;
		theVtxFileData = vtxFileData;
		theModelName = modelName;
		theOutputPath = FileManager.GetPath(outputPathFileName);
		theOutputFileNameWithoutExtension = Path.GetFileNameWithoutExtension(outputPathFileName);
	}

	public SourceQcFile49(StreamWriter outputFileStream, string outputPathFileName, SourceMdlFileData49 mdlFileData, string modelName)
	{
		theOutputFileStreamWriter = outputFileStream;
		theMdlFileData = mdlFileData;
		theModelName = modelName;
		theOutputPath = FileManager.GetPath(outputPathFileName);
		theOutputFileNameWithoutExtension = Path.GetFileNameWithoutExtension(outputPathFileName);
	}

	public SourceQcFile49(StreamWriter outputFileStream, SourceMdlFileData49 mdlFileData, string modelName)
	{
		theOutputFileStreamWriter = outputFileStream;
		theMdlFileData = mdlFileData;
		theModelName = modelName;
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

	public void WriteUpAxisCommand()
	{
		if (theMdlFileData.theUpAxisYCommandWasUsed)
		{
			string line = "";
			theOutputFileStreamWriter.WriteLine();
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? (line + "$upaxis Y") : (line + "$UpAxis Y"));
			theOutputFileStreamWriter.WriteLine(line);
		}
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

	public void WriteConstantDirectionalLightCommand()
	{
		string line = "";
		if ((theMdlFileData.flags & 0x2000) > 0)
		{
			theOutputFileStreamWriter.WriteLine();
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$constantdirectionallight " : "$ConstantDirectionalLight ");
			line += Conversions.ToString((double)(int)theMdlFileData.directionalLightDot / 255.0);
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteModelCommand(SourceMdlBodyPart aBodyPart)
	{
		string line = "";
		List<string> eyeballNames = new List<string>();
		SourceMdlModel aBodyModel = aBodyPart.theModels[0];
		int bodyPartIndex = theMdlFileData.theBodyParts.IndexOf(aBodyPart);
		aBodyModel.theSmdFileNames[0] = SourceFileNamesModule.CreateBodyGroupSmdFileName(aBodyModel.theSmdFileNames[0], bodyPartIndex, 0, 0, theModelName, new string(aBodyPart.theModels[0].name));
		line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$model " : "$Model ");
		line += "\"";
		line += aBodyPart.theName;
		line += "\" \"";
		line += aBodyModel.theSmdFileNames[0];
		line += "\"";
		line += " {";
		theOutputFileStreamWriter.WriteLine(line);
		WriteEyeballLines(aBodyPart, ref eyeballNames);
		WriteEyelidLines(aBodyPart, eyeballNames);
		if (bodyPartIndex == 0)
		{
			WriteMouthLines();
		}
		theBodyPartForFlexWriting = aBodyPart;
		WriteGroup("flex", WriteGroupFlex, includeLineIsCommented: false, includeLineIsIndented: true);
		line = "}";
		theOutputFileStreamWriter.WriteLine(line);
	}

	private void WriteEyeballLines(SourceMdlBodyPart aBodyPart, ref List<string> eyeballNames)
	{
		string line = "";
		SourceVector poseToBone0 = new SourceVector();
		SourceVector poseToBone1 = new SourceVector();
		SourceVector poseToBone2 = new SourceVector();
		SourceVector poseToBone3 = new SourceVector();
		SourceVector eyeballPosition = new SourceVector();
		checked
		{
			if (aBodyPart.theModels == null || aBodyPart.theModels.Count <= 0)
			{
				return;
			}
			SourceMdlModel aModel = aBodyPart.theModels[0];
			if (aModel.theEyeballs == null || aModel.theEyeballs.Count <= 0)
			{
				return;
			}
			line = "";
			theOutputFileStreamWriter.WriteLine(line);
			int num = aModel.theEyeballs.Count - 1;
			for (int eyeballIndex = 0; eyeballIndex <= num; eyeballIndex++)
			{
				SourceMdlEyeball anEyeball = aModel.theEyeballs[eyeballIndex];
				SourceMdlBone aBone = theMdlFileData.theBones[anEyeball.boneIndex];
				eyeballPosition = MathModule.VectorITransform(anEyeball.org, aBone.poseToBoneColumn0, aBone.poseToBoneColumn1, aBone.poseToBoneColumn2, aBone.poseToBoneColumn3);
				double diameter = anEyeball.radius * 2.0;
				double angle = Math.Round(MathModule.RadiansToDegrees(Math.Atan(anEyeball.zOffset)), 6);
				double irisScale = 1.0 / anEyeball.irisScale;
				if (eyeballIndex == 0 && angle > 0.0)
				{
					eyeballNames.Add("eye_right");
				}
				else if (eyeballIndex == 1 && angle < 0.0)
				{
					eyeballNames.Add("eye_left");
				}
				else
				{
					eyeballNames.Add("eye_" + eyeballIndex.ToString(StudioDefaults.InternalNumberFormat));
				}
				string eyeballTextureName;
				if (anEyeball.theTextureIndex == -1)
				{
					eyeballTextureName = "[unknown_texture]";
					int num2 = aModel.theEyeballs.Count - 1;
					for (int i = 0; i <= num2; i++)
					{
						if (i != eyeballIndex && aModel.theEyeballs[i].theTextureIndex > -1)
						{
							eyeballTextureName = theMdlFileData.theModifiedTextureFileNames[aModel.theEyeballs[i].theTextureIndex];
							break;
						}
					}
				}
				else
				{
					eyeballTextureName = theMdlFileData.theModifiedTextureFileNames[anEyeball.theTextureIndex];
				}
				line = "\t";
				line += "eyeball \"";
				line += eyeballNames[eyeballIndex];
				line += "\" \"";
				line += theMdlFileData.theBones[anEyeball.boneIndex].theName;
				line += "\" ";
				line += eyeballPosition.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += eyeballPosition.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += eyeballPosition.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " \"";
				line += eyeballTextureName;
				line += "\" ";
				line += diameter.ToString("0.######", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += angle.ToString("0.######", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += "\"iris_unused\"";
				line += " ";
				line += Math.Round(irisScale, 6).ToString("0.######", StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
				theMdlFileData.theFlexDescs[anEyeball.upperLidFlexDesc].theDescIsUsedByEyelid = true;
				theMdlFileData.theFlexDescs[anEyeball.lowerLidFlexDesc].theDescIsUsedByEyelid = true;
			}
		}
	}

	private void WriteEyelidLines(SourceMdlBodyPart aBodyPart, List<string> eyeballNames)
	{
		string line = "";
		checked
		{
			int bodyPartIndex = theMdlFileData.theBodyParts.IndexOf(aBodyPart);
			if (aBodyPart.theModels == null || aBodyPart.theModels.Count <= 0)
			{
				return;
			}
			SourceMdlModel aModel = aBodyPart.theModels[0];
			if (aModel.theEyeballs == null || aModel.theEyeballs.Count <= 0)
			{
				return;
			}
			line = "";
			theOutputFileStreamWriter.WriteLine(line);
			int num = aModel.theEyeballs.Count - 1;
			for (int eyeballIndex = 0; eyeballIndex <= num; eyeballIndex++)
			{
				SourceMdlEyeball anEyeball = aModel.theEyeballs[eyeballIndex];
				if (anEyeball.upperLidFlexDesc == anEyeball.upperFlexDesc[0])
				{
					continue;
				}
				string eyelidName = theMdlFileData.theFlexDescs[anEyeball.upperLidFlexDesc].theName;
				line = "\t";
				line += "eyelid ";
				line += eyelidName;
				line += " \"";
				line += SourceFileNamesModule.GetVtaFileName(theModelName, bodyPartIndex);
				line += "\" ";
				line += "lowerer ";
				int frameIndex = 0;
				int num2 = aBodyPart.theFlexFrames.Count - 1;
				for (int flexFrameIndex = 1; flexFrameIndex <= num2; flexFrameIndex++)
				{
					FlexFrame aFlexFrame = aBodyPart.theFlexFrames[flexFrameIndex];
					if ((Operators.CompareString(aFlexFrame.flexName, eyelidName, TextCompare: false) == 0 || (aFlexFrame.flexHasPartner && Operators.CompareString(aFlexFrame.flexPartnerName, eyelidName, TextCompare: false) == 0)) && aFlexFrame.flexes[0].target0 == -11.0)
					{
						frameIndex = flexFrameIndex;
						break;
					}
				}
				line += frameIndex.ToString(StudioDefaults.InternalNumberFormat);
				line += " ";
				line += anEyeball.upperTarget[0].ToString("0.##", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += "neutral 0";
				line += " ";
				line += anEyeball.upperTarget[1].ToString("0.##", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += "raiser ";
				frameIndex = 0;
				int num3 = aBodyPart.theFlexFrames.Count - 1;
				for (int i = 1; i <= num3; i++)
				{
					FlexFrame aFlexFrame = aBodyPart.theFlexFrames[i];
					if ((Operators.CompareString(aFlexFrame.flexName, eyelidName, TextCompare: false) == 0 || (aFlexFrame.flexHasPartner && Operators.CompareString(aFlexFrame.flexPartnerName, eyelidName, TextCompare: false) == 0)) && aFlexFrame.flexes[0].target3 == 11.0)
					{
						frameIndex = i;
						break;
					}
				}
				line += frameIndex.ToString(StudioDefaults.InternalNumberFormat);
				line += " ";
				line += anEyeball.upperTarget[2].ToString("0.##", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += "split ";
				line += GetSplitNumber(eyelidName);
				line += " eyeball \"";
				line += eyeballNames[eyeballIndex];
				line += "\"";
				theOutputFileStreamWriter.WriteLine(line);
				theMdlFileData.theFlexDescs[anEyeball.upperLidFlexDesc].theDescIsUsedByFlex = true;
				theMdlFileData.theFlexDescs[anEyeball.upperFlexDesc[0]].theDescIsUsedByFlex = true;
				theMdlFileData.theFlexDescs[anEyeball.upperFlexDesc[1]].theDescIsUsedByFlex = true;
				theMdlFileData.theFlexDescs[anEyeball.upperFlexDesc[2]].theDescIsUsedByFlex = true;
				eyelidName = theMdlFileData.theFlexDescs[anEyeball.lowerLidFlexDesc].theName;
				line = "\t";
				line += "eyelid ";
				line += eyelidName;
				line += " \"";
				line += SourceFileNamesModule.GetVtaFileName(theModelName, bodyPartIndex);
				line += "\" ";
				line += "lowerer ";
				frameIndex = 0;
				int num4 = aBodyPart.theFlexFrames.Count - 1;
				for (int j = 1; j <= num4; j++)
				{
					FlexFrame aFlexFrame = aBodyPart.theFlexFrames[j];
					if ((Operators.CompareString(aFlexFrame.flexName, eyelidName, TextCompare: false) == 0 || (aFlexFrame.flexHasPartner && Operators.CompareString(aFlexFrame.flexPartnerName, eyelidName, TextCompare: false) == 0)) && aFlexFrame.flexes[0].target0 == -11.0)
					{
						frameIndex = j;
						break;
					}
				}
				line += frameIndex.ToString(StudioDefaults.InternalNumberFormat);
				line += " ";
				line += anEyeball.lowerTarget[0].ToString("0.##", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += "neutral 0";
				line += " ";
				line += anEyeball.lowerTarget[1].ToString("0.##", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += "raiser ";
				frameIndex = 0;
				int num5 = aBodyPart.theFlexFrames.Count - 1;
				for (int k = 1; k <= num5; k++)
				{
					FlexFrame aFlexFrame = aBodyPart.theFlexFrames[k];
					if ((Operators.CompareString(aFlexFrame.flexName, eyelidName, TextCompare: false) == 0 || (aFlexFrame.flexHasPartner && Operators.CompareString(aFlexFrame.flexPartnerName, eyelidName, TextCompare: false) == 0)) && aFlexFrame.flexes[0].target3 == 11.0)
					{
						frameIndex = k;
						break;
					}
				}
				line += frameIndex.ToString(StudioDefaults.InternalNumberFormat);
				line += " ";
				line += anEyeball.lowerTarget[2].ToString("0.##", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += "split ";
				line += GetSplitNumber(eyelidName);
				line += " eyeball \"";
				line += eyeballNames[eyeballIndex];
				line += "\"";
				theOutputFileStreamWriter.WriteLine(line);
				theMdlFileData.theFlexDescs[anEyeball.lowerLidFlexDesc].theDescIsUsedByFlex = true;
				theMdlFileData.theFlexDescs[anEyeball.lowerFlexDesc[0]].theDescIsUsedByFlex = true;
				theMdlFileData.theFlexDescs[anEyeball.lowerFlexDesc[1]].theDescIsUsedByFlex = true;
				theMdlFileData.theFlexDescs[anEyeball.lowerFlexDesc[2]].theDescIsUsedByFlex = true;
			}
		}
	}

	private string GetSplitNumber(string eyelidName)
	{
		if (eyelidName.Contains("right"))
		{
			return "1";
		}
		if (eyelidName.Contains("left"))
		{
			return "-1";
		}
		return "0";
	}

	private void WriteMouthLines()
	{
		string line = "";
		checked
		{
			if (theMdlFileData.theMouths != null && theMdlFileData.theMouths.Count > 0)
			{
				line = "";
				theOutputFileStreamWriter.WriteLine(line);
				int num = theMdlFileData.theMouths.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					SourceMdlMouth aMouth = theMdlFileData.theMouths[i];
					double offsetX = Math.Round(aMouth.forward.x, 3);
					double offsetY = Math.Round(aMouth.forward.y, 3);
					double offsetZ = Math.Round(aMouth.forward.z, 3);
					line = "\t";
					line += "mouth ";
					line += i.ToString(StudioDefaults.InternalNumberFormat);
					line += " \"";
					line += theMdlFileData.theFlexDescs[aMouth.flexDescIndex].theName;
					line += "\" \"";
					line += theMdlFileData.theBones[aMouth.boneIndex].theName;
					line += "\" ";
					line += offsetX.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += offsetY.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += offsetZ.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					theMdlFileData.theFlexDescs[aMouth.flexDescIndex].theDescIsUsedByFlex = true;
				}
			}
		}
	}

	private void WriteGroupFlex()
	{
		if (theBodyPartForFlexWriting.theFlexFrames != null && theBodyPartForFlexWriting.theFlexFrames.Count > 1)
		{
			WriteFlexLines();
			WriteFlexControllerLines();
			WriteFlexRuleLines();
		}
	}

	private void WriteFlexLines()
	{
		string line = "";
		int bodyPartIndex = theMdlFileData.theBodyParts.IndexOf(theBodyPartForFlexWriting);
		line = "";
		theOutputFileStreamWriter.WriteLine(line);
		line = "\t";
		line += "flexfile";
		line += " \"";
		line += SourceFileNamesModule.GetVtaFileName(theModelName, bodyPartIndex);
		line += "\" ";
		theOutputFileStreamWriter.WriteLine(line);
		line = "\t";
		line += "{";
		theOutputFileStreamWriter.WriteLine(line);
		line = "\t";
		line += "\t";
		line += "defaultflex frame 0";
		theOutputFileStreamWriter.WriteLine(line);
		checked
		{
			int num = theBodyPartForFlexWriting.theFlexFrames.Count - 1;
			for (int frameIndex = 1; frameIndex <= num; frameIndex++)
			{
				FlexFrame aFlexFrame = theBodyPartForFlexWriting.theFlexFrames[frameIndex];
				line = "\t";
				line += "\t";
				if (theMdlFileData.theFlexDescs[aFlexFrame.flexes[0].flexDescIndex].theDescIsUsedByEyelid)
				{
					line += "// Already in eyelid lines: ";
				}
				if (aFlexFrame.flexHasPartner)
				{
					line += "flexpair \"";
					line += aFlexFrame.flexName.Substring(0, aFlexFrame.flexName.Length - 1);
				}
				else
				{
					line += "flex \"";
					line += aFlexFrame.flexName;
				}
				line += "\"";
				if (aFlexFrame.flexHasPartner)
				{
					line += " ";
					line += aFlexFrame.flexSplit.ToString("0.######", StudioDefaults.InternalNumberFormat);
				}
				line += " frame ";
				line += Conversions.ToString(frameIndex);
				theOutputFileStreamWriter.WriteLine(line);
			}
			line = "\t";
			line += "}";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	private void WriteFlexControllerLines()
	{
		string line = "";
		if (theMdlFileData.theFlexControllers == null || theMdlFileData.theFlexControllers.Count <= 0)
		{
			return;
		}
		List<string> flexControllerNames = new List<string>();
		line = "";
		theOutputFileStreamWriter.WriteLine(line);
		checked
		{
			int num = theMdlFileData.theFlexControllers.Count - 1;
			for (int flexControllerIndex = 0; flexControllerIndex <= num; flexControllerIndex++)
			{
				SourceMdlFlexController aFlexController = theMdlFileData.theFlexControllers[flexControllerIndex];
				string commentOperatorText;
				if (flexControllerNames.Contains(aFlexController.theName))
				{
					line = "\t";
					line += "// Although in the original model, the line below is a duplicate of a line above and is commented-out to avoid problems in Source Filmmaker (and possibly other tools).";
					theOutputFileStreamWriter.WriteLine(line);
					commentOperatorText = "//";
				}
				else
				{
					flexControllerNames.Add(aFlexController.theName);
					commentOperatorText = "";
				}
				if (Operators.CompareString(aFlexController.theType, "eyes", TextCompare: false) != 0 || (Operators.CompareString(aFlexController.theName, "eyes_updown", TextCompare: false) != 0 && Operators.CompareString(aFlexController.theName, "eyes_rightleft", TextCompare: false) != 0) || theBodyPartForFlexWriting.theEyeballOptionIsUsed)
				{
					line = "\t";
					line += commentOperatorText;
					line += "flexcontroller ";
					line += aFlexController.theType;
					line += " ";
					line += "range ";
					line += aFlexController.min.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aFlexController.max.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " \"";
					line += aFlexController.theName;
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	private void WriteFlexRuleLines()
	{
		string line = "";
		if (theMdlFileData.theFlexRules == null || theMdlFileData.theFlexRules.Count <= 0)
		{
			return;
		}
		line = "";
		theOutputFileStreamWriter.WriteLine(line);
		checked
		{
			int num = theMdlFileData.theFlexDescs.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlFlexDesc flexDesc = theMdlFileData.theFlexDescs[i];
				if (!flexDesc.theDescIsUsedByFlex && flexDesc.theDescIsUsedByFlexRule)
				{
					line = "\t";
					line += "localvar ";
					line += flexDesc.theName;
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
			int num2 = theMdlFileData.theFlexRules.Count - 1;
			for (int j = 0; j <= num2; j++)
			{
				SourceMdlFlexRule aFlexRule = theMdlFileData.theFlexRules[j];
				line = Common.GetFlexRule(theMdlFileData.theFlexDescs, theMdlFileData.theFlexControllers, aFlexRule);
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
	}

	private double Clamp(double val, double min, double max)
	{
		if (val > max)
		{
			return max;
		}
		if (val < min)
		{
			return min;
		}
		return val;
	}

	private double RemapValClamped(double val, double A, double B, double C, double D)
	{
		if (A == B)
		{
			return 0.0;
		}
		double cVal = (val - A) / (B - A);
		cVal = Clamp(cVal, 0.0, 1.0);
		return C + (D - C) * cVal;
	}

	public void WriteGroupLod()
	{
		WriteLodCommand();
	}

	private void WriteLodCommand()
	{
		string line = "";
		if (theVtxFileData == null || theMdlFileData.theBodyParts == null || theVtxFileData.theVtxBodyParts == null || theVtxFileData.theVtxBodyParts[0].theVtxModels == null || theVtxFileData.theVtxBodyParts[0].theVtxModels[0].theVtxModelLods == null)
		{
			return;
		}
		SortedList<float, List<LodQcInfo>> aLodList = new SortedList<float, List<LodQcInfo>>();
		SortedList<float, bool> aLodListOfFacialFlags = new SortedList<float, bool>();
		checked
		{
			int num = theVtxFileData.theVtxBodyParts.Count - 1;
			int lodIndex;
			for (int bodyPartIndex = 0; bodyPartIndex <= num; bodyPartIndex++)
			{
				SourceVtxBodyPart07 aBodyPart = theVtxFileData.theVtxBodyParts[bodyPartIndex];
				if (aBodyPart.theVtxModels == null)
				{
					continue;
				}
				int num2 = aBodyPart.theVtxModels.Count - 1;
				for (int modelIndex = 0; modelIndex <= num2; modelIndex++)
				{
					SourceVtxModel07 aVtxModel = aBodyPart.theVtxModels[modelIndex];
					if (aVtxModel.theVtxModelLods == null)
					{
						continue;
					}
					SourceMdlModel aBodyModel = theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex];
					if (aBodyModel.name[0] == '\0' && aVtxModel.theVtxModelLods[0].theVtxMeshes == null)
					{
						continue;
					}
					int num3 = theVtxFileData.lodCount - 1;
					for (lodIndex = 1; lodIndex <= num3 && lodIndex < aVtxModel.theVtxModelLods.Count; lodIndex++)
					{
						float switchPoint = aVtxModel.theVtxModelLods[lodIndex].switchPoint;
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
				float switchPoint = aLodList.Keys[lodListIndex];
				if (switchPoint == -1f)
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
			{
				SourceVtxMaterialReplacementList07 materialReplacementList = theVtxFileData.theVtxMaterialReplacementLists[lodIndex];
				if (materialReplacementList.theVtxMaterialReplacements != null)
				{
					foreach (SourceVtxMaterialReplacement07 materialReplacement in materialReplacementList.theVtxMaterialReplacements)
					{
						line = "\t";
						line += "replacematerial ";
						line += "\"";
						line += theMdlFileData.theModifiedTextureFileNames[materialReplacement.materialIndex];
						line += "\" \"";
						line += materialReplacement.theName;
						line += "\"";
						theOutputFileStreamWriter.WriteLine(line);
					}
				}
			}
			foreach (SourceMdlBone aBone in theMdlFileData.theBones)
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

	public void WriteNoForcedFadeCommand()
	{
		string line = "";
		if ((theMdlFileData.flags & 0x800) > 0)
		{
			theOutputFileStreamWriter.WriteLine();
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$noforcedfade" : "$NoForcedFade");
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteForcePhonemeCrossfadeCommand()
	{
		string line = "";
		if ((theMdlFileData.flags & 0x1000) > 0)
		{
			theOutputFileStreamWriter.WriteLine();
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$forcephonemecrossfade" : "$ForcePhonemeCrossFade");
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WritePoseParameterCommand()
	{
		string line = "";
		checked
		{
			if (theMdlFileData.thePoseParamDescs != null)
			{
				line = "";
				theOutputFileStreamWriter.WriteLine(line);
				int num = theMdlFileData.thePoseParamDescs.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					SourceMdlPoseParamDesc aPoseParamDesc = theMdlFileData.thePoseParamDescs[i];
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$poseparameter \"" : "$PoseParameter \"");
					line += aPoseParamDesc.theName;
					line += "\" ";
					line += aPoseParamDesc.startingValue.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aPoseParamDesc.endingValue.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " loop ";
					line += aPoseParamDesc.loopingRange.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	public void WriteAmbientBoostCommand()
	{
		string line = "";
		if ((theMdlFileData.version == 44 && (theMdlFileData.flags & 0x8000) > 0) || (theMdlFileData.version >= 45 && (theMdlFileData.flags & 0x10000) > 0))
		{
			theOutputFileStreamWriter.WriteLine();
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$ambientboost" : "$AmbientBoost");
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteOpaqueCommand()
	{
		string line = "";
		if ((theMdlFileData.flags & 4) > 0)
		{
			theOutputFileStreamWriter.WriteLine();
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$opaque" : "$Opaque");
			theOutputFileStreamWriter.WriteLine(line);
		}
		else if ((theMdlFileData.flags & 8) > 0)
		{
			theOutputFileStreamWriter.WriteLine();
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$mostlyopaque" : "$MostlyOpaque");
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteObsoleteCommand()
	{
		string line = "";
		if ((theMdlFileData.flags & 0x200) > 0)
		{
			theOutputFileStreamWriter.WriteLine();
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$obsolete" : "$Obsolete");
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteCastTextureShadowsCommand()
	{
		string line = "";
		if ((theMdlFileData.flags & 0x40000) > 0)
		{
			theOutputFileStreamWriter.WriteLine();
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$casttextureshadows" : "$CastTextureShadows");
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteDoNotCastShadowsCommand()
	{
		string line = "";
		if ((theMdlFileData.flags & 0x20000) > 0)
		{
			theOutputFileStreamWriter.WriteLine();
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$donotcastshadows" : "$DoNotCastShadows");
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteCdMaterialsCommand()
	{
		string line = "";
		List<string> texturePaths = theMdlFileData.theModifiedTexturePaths;
		checked
		{
			if (texturePaths != null)
			{
				line = "";
				theOutputFileStreamWriter.WriteLine(line);
				int num = texturePaths.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					string aTexturePath = texturePaths[i];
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
		List<string> textureFileNames = theMdlFileData.theModifiedTextureFileNames;
		if (theMdlFileData.theSkinFamilies == null || theMdlFileData.theSkinFamilies.Count <= 0 || textureFileNames == null || textureFileNames.Count <= 0 || theMdlFileData.skinReferenceCount <= 0)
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
				List<string> textureFileNamesForSkinFamily = new List<string>(skinReferenceCount);
				int num2 = skinReferenceCount - 1;
				for (int j = 0; j <= num2; j++)
				{
					string aTextureFileName = textureFileNames[aSkinFamily[j]];
					textureFileNamesForSkinFamily.Add(aTextureFileName);
				}
				skinFamiliesOfTextureFileNames.Add(textureFileNamesForSkinFamily);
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
			if (StudioDefaults.DecompileDebugInfoFilesIsChecked && theMdlFileData.theTextures != null)
			{
				string line = "";
				theOutputFileStreamWriter.WriteLine(line);
				line = "// This list shows the VMT file names used in the SMD files.";
				theOutputFileStreamWriter.WriteLine(line);
				int num = theMdlFileData.theTextures.Count - 1;
				for (int j = 0; j <= num; j++)
				{
					SourceMdlTexture aTexture = theMdlFileData.theTextures[j];
					line = "// \"";
					line += FileManager.GetCleanPathFileName(aTexture.thePathFileName, returnFullPathFileName: false);
					line += ".vmt\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	public void WriteAttachmentCommand()
	{
		string line = "";
		if (theMdlFileData.theAttachments == null)
		{
			return;
		}
		line = "";
		theOutputFileStreamWriter.WriteLine(line);
		checked
		{
			int num = theMdlFileData.theAttachments.Count - 1;
			double angleX = default;
			double angleY = default;
			double angleZ = default;
			for (int attachmentIndex = 0; attachmentIndex <= num; attachmentIndex++)
			{
				SourceMdlAttachment anAttachment = theMdlFileData.theAttachments[attachmentIndex];
				if (attachmentIndex != theMdlFileData.illumPositionAttachmentNumber - 1)
				{
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$attachment " : "$Attachment ");
					if (Operators.CompareString(anAttachment.theName, "", TextCompare: false) == 0)
					{
						line += attachmentIndex.ToString(StudioDefaults.InternalNumberFormat);
					}
					else
					{
						line += "\"";
						line += anAttachment.theName;
						line += "\"";
					}
					line += " \"";
					line += theMdlFileData.theBones[anAttachment.localBoneIndex].theName;
					line += "\"";
					line += " ";
					MathModule.ConvertRotationMatrixToDegrees(anAttachment.localM11, anAttachment.localM21, anAttachment.localM31, anAttachment.localM12, anAttachment.localM22, anAttachment.localM32, anAttachment.localM33, ref angleX, ref angleY, ref angleZ);
					double offsetX = Math.Round(anAttachment.localM14, 2);
					double offsetY = Math.Round(anAttachment.localM24, 2);
					double offsetZ = Math.Round(anAttachment.localM34, 2);
					angleX = Math.Round(angleX, 2);
					angleY = Math.Round(angleY, 2);
					angleZ = Math.Round(angleZ, 2);
					line += offsetX.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += offsetY.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += offsetZ.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " rotate ";
					line += angleY.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += (0.0 - angleZ).ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += (0.0 - angleX).ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	public void WriteIncludeModelCommands()
	{
		string line = "";
		checked
		{
			if (theMdlFileData.theModelGroups != null)
			{
				line = "";
				theOutputFileStreamWriter.WriteLine(line);
				int num = theMdlFileData.theModelGroups.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					SourceMdlModelGroup aModelGroup = theMdlFileData.theModelGroups[i];
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$includemodel " : "$IncludeModel ");
					line += "\"";
					line = ((!aModelGroup.theFileName.StartsWith("models/")) ? (line + aModelGroup.theFileName) : (line + aModelGroup.theFileName.Substring(7)));
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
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

	public void WriteJointSurfacePropCommand()
	{
		string line = "";
		if (theMdlFileData.theBones == null)
		{
			return;
		}
		bool emptyLineIsAlreadyWritten = false;
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlBone aBone = theMdlFileData.theBones[i];
				if (Operators.CompareString(aBone.theSurfacePropName, theMdlFileData.theSurfacePropName, TextCompare: false) != 0)
				{
					if (!emptyLineIsAlreadyWritten)
					{
						line = "";
						theOutputFileStreamWriter.WriteLine(line);
						emptyLineIsAlreadyWritten = true;
					}
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$jointsurfaceprop " : "$JointSurfaceProp ");
					line += "\"";
					line += aBone.theName;
					line += "\"";
					line += " ";
					line += "\"";
					line += aBone.theSurfacePropName;
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	public void WriteContentsCommand()
	{
		if (theMdlFileData.contents > 0)
		{
			string line = "";
			line = "";
			theOutputFileStreamWriter.WriteLine(line);
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$contents" : "$Contents");
			line += GetContentsFlags(theMdlFileData.contents);
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteJointContentsCommand()
	{
		string line = "";
		if (theMdlFileData.theBones == null)
		{
			return;
		}
		bool emptyLineIsAlreadyWritten = false;
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlBone aBone = theMdlFileData.theBones[i];
				if (aBone.contents != theMdlFileData.contents)
				{
					if (!emptyLineIsAlreadyWritten)
					{
						line = "";
						theOutputFileStreamWriter.WriteLine(line);
						emptyLineIsAlreadyWritten = true;
					}
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$jointcontents " : "$JointContents ");
					line += "\"";
					line += aBone.theName;
					line += "\"";
					line += GetContentsFlags(aBone.contents);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	private string GetContentsFlags(int contentsFlags)
	{
		string flagNames = "";
		if ((contentsFlags & 8) > 0)
		{
			flagNames += " ";
			flagNames += "\"";
			flagNames += "grate";
			flagNames += "\"";
		}
		if ((contentsFlags & 0x2000000) > 0)
		{
			flagNames += " ";
			flagNames += "\"";
			flagNames += "monster";
			flagNames += "\"";
		}
		if ((contentsFlags & 0x20000000) > 0)
		{
			flagNames += " ";
			flagNames += "\"";
			flagNames += "ladder";
			flagNames += "\"";
		}
		if ((contentsFlags & 1) > 0)
		{
			flagNames += " ";
			flagNames += "\"";
			flagNames += "solid";
			flagNames += "\"";
		}
		if (Operators.CompareString(flagNames, "", TextCompare: false) == 0)
		{
			flagNames += " ";
			flagNames += "\"";
			flagNames += "notsolid";
			flagNames += "\"";
		}
		return flagNames;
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

	public void WriteMaxEyeDeflectionCommand()
	{
		if ((double)theMdlFileData.maxEyeDeflection < -1E-07 || (double)theMdlFileData.maxEyeDeflection > 1E-07)
		{
			string line = "";
			double deflection = Math.Acos(theMdlFileData.maxEyeDeflection);
			deflection = MathModule.RadiansToDegrees(deflection);
			deflection = Math.Round(deflection, 3);
			line = "";
			theOutputFileStreamWriter.WriteLine(line);
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$maxeyedeflection " : "$MaxEyeDeflection ");
			line += deflection.ToString("0.######", StudioDefaults.InternalNumberFormat);
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteIllumPositionCommand()
	{
		string illumPosBoneName = "";
		double offsetX;
		double offsetY;
		double offsetZ;
		if (theMdlFileData.illumPositionAttachmentNumber == 0)
		{
			offsetX = Math.Round(theMdlFileData.illuminationPosition.y, 3);
			offsetY = 0.0 - Math.Round(theMdlFileData.illuminationPosition.x, 3);
			offsetZ = Math.Round(theMdlFileData.illuminationPosition.z, 3);
		}
		else
		{
			SourceMdlAttachment illumPosAttachment = theMdlFileData.theAttachments[checked(theMdlFileData.illumPositionAttachmentNumber - 1)];
			offsetX = Math.Round(illumPosAttachment.localM14, 2);
			offsetY = Math.Round(illumPosAttachment.localM24, 2);
			offsetZ = Math.Round(illumPosAttachment.localM34, 2);
			illumPosBoneName = theMdlFileData.theBones[illumPosAttachment.localBoneIndex].theName;
		}
		string line = "";
		theOutputFileStreamWriter.WriteLine(line);
		line = "";
		line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? (line + "$illumposition ") : (line + "$IllumPosition "));
		line += offsetX.ToString("0.######", StudioDefaults.InternalNumberFormat);
		line += " ";
		line += offsetY.ToString("0.######", StudioDefaults.InternalNumberFormat);
		line += " ";
		line += offsetZ.ToString("0.######", StudioDefaults.InternalNumberFormat);
		if (Operators.CompareString(illumPosBoneName, "", TextCompare: false) != 0)
		{
			line += " \"";
			line += illumPosBoneName;
			line += "\"";
		}
		theOutputFileStreamWriter.WriteLine(line);
	}

	public void WriteGroupAnimation()
	{
		WriteAnimBlockSizeCommand();
		WriteBoneSaveFrameCommand();
		WriteSectionFramesCommand();
		WritePoseParameterCommand();
		WriteIkChainCommand();
		WriteIkAutoPlayLockCommand();
		FillInWeightLists();
		WriteWeightListCommand();
		{
			WriteCorrectiveAnimationBlock();
			WriteAnimationOrDeclareAnimationCommand();
		}
		{
			WriteSequenceOrDeclareSequenceCommand();
		}
		WriteIncludeModelCommands();
	}

	private void WriteAnimBlockSizeCommand()
	{
		string line = "";
		if (theMdlFileData.animBlockCount > 0)
		{
			theOutputFileStreamWriter.WriteLine();
			line = "// The 32 below is a guess until further is known about the format.";
			theOutputFileStreamWriter.WriteLine(line);
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$animblocksize" : "$AnimBlockSize");
			line += " ";
			line += "32";
			if (theMdlFileData.theAnimBlockSizeNoStallOptionIsUsed && theMdlFileData.version == 49)
			{
				line += " ";
				line += "nostall";
			}
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	private void WriteSectionFramesCommand()
	{
		string line = "";
		if (theMdlFileData.theSectionFrameCount > 0)
		{
			theOutputFileStreamWriter.WriteLine();
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$sectionframes" : "$SectionFrames");
			line += " ";
			line += theMdlFileData.theSectionFrameCount.ToString(StudioDefaults.InternalNumberFormat);
			line += " ";
			line += theMdlFileData.theSectionFrameMinFrameCount.ToString(StudioDefaults.InternalNumberFormat);
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	private void FillInWeightLists()
	{
		if (theMdlFileData.theSequenceDescs == null)
		{
			return;
		}
		checked
		{
			int num = theMdlFileData.theSequenceDescs.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlSequenceDesc aSeqDesc = theMdlFileData.theSequenceDescs[i];
				{
					if (aSeqDesc.theBoneWeights == null || aSeqDesc.theBoneWeights.Count <= 0 || aSeqDesc.theBoneWeightsAreDefault)
					{
						continue;
					}
					int num2 = theMdlFileData.theWeightLists.Count - 1;
					int aWeightListIndex;
					SourceMdlWeightList aWeightList;
					for (aWeightListIndex = 0; aWeightListIndex <= num2; aWeightListIndex++)
					{
						aWeightList = theMdlFileData.theWeightLists[aWeightListIndex];
						if (GenericsModule.ListsAreEqual(aSeqDesc.theBoneWeights, aWeightList.theWeights))
						{
							break;
						}
					}
					if (aWeightListIndex < theMdlFileData.theWeightLists.Count)
					{
						aSeqDesc.theWeightListIndex = aWeightListIndex;
						continue;
					}
					aWeightList = new SourceMdlWeightList();
					aWeightList.theName = "weights_" + aSeqDesc.theName;
					foreach (double theBoneWeight in aSeqDesc.theBoneWeights)
					{
						double value = theBoneWeight;
						aWeightList.theWeights.Add(value);
					}
					theMdlFileData.theWeightLists.Add(aWeightList);
					aSeqDesc.theWeightListIndex = theMdlFileData.theWeightLists.Count - 1;
				}
			}
		}
	}

	private void WriteWeightListCommand()
	{
		string line = "";
		string commentTag = "";
		checked
		{
			foreach (SourceMdlWeightList aWeightList in theMdlFileData.theWeightLists)
			{
				theOutputFileStreamWriter.WriteLine();
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$weightlist " : "$WeightList ");
				line += "\"";
				line += aWeightList.theName;
				line += "\"";
				line += " {";
				theOutputFileStreamWriter.WriteLine(commentTag + line);
				int num = aWeightList.theWeights.Count - 1;
				for (int boneWeightIndex = 0; boneWeightIndex <= num; boneWeightIndex++)
				{
					line = "\t";
					line += " \"";
					line += theMdlFileData.theBones[boneWeightIndex].theName;
					line += "\" ";
					line += aWeightList.theWeights[boneWeightIndex].ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(commentTag + line);
				}
				line = "}";
				theOutputFileStreamWriter.WriteLine(commentTag + line);
			}
		}
	}

	private void WriteCorrectiveAnimationBlock()
	{
		if (theMdlFileData.theCorrectiveAnimationDescs == null)
		{
			return;
		}
		string line = "";
		foreach (SourceMdlAnimationDesc49 anAnimationDesc in theMdlFileData.theCorrectiveAnimationDescs)
		{
			string correctiveAnimationSmdRelativePathFileName = SourceFileNamesModule.CreateCorrectiveAnimationSmdRelativePathFileName(anAnimationDesc.theName, theModelName);
			theOutputFileStreamWriter.WriteLine();
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$animation" : "$Animation");
			string animationName = Path.GetFileNameWithoutExtension(correctiveAnimationSmdRelativePathFileName);
			line += " \"";
			line += animationName;
			line += "\" \"";
			line += correctiveAnimationSmdRelativePathFileName;
			line += "\"";
			line += " {";
			theOutputFileStreamWriter.WriteLine(line);
			line = "}";
			theOutputFileStreamWriter.WriteLine(line);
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
				SourceMdlAnimationDesc49 anAnimationDesc = theMdlFileData.theAnimationDescs[i];
				if (Operators.CompareString(anAnimationDesc.theName, "", TextCompare: false) == 0 || Operators.CompareString(Conversions.ToString(anAnimationDesc.theName[0]), "@", TextCompare: false) != 0)
				{
					WriteAnimationLine(anAnimationDesc);
				}
			}
		}
	}

	private void WriteAnimationLine(SourceMdlAnimationDesc49 anAnimationDesc)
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

	private void WriteSequenceOrDeclareSequenceCommand()
	{
		checked
		{
			if (theMdlFileData.theSequenceDescs != null)
			{
				int num = theMdlFileData.theSequenceDescs.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					SourceMdlSequenceDesc aSequenceDesc = theMdlFileData.theSequenceDescs[i];
					WriteSequenceLine(aSequenceDesc);
				}
			}
		}
	}

	private void WriteSequenceLine(SourceMdlSequenceDesc aSequenceDesc)
	{
		string line = "";
		theOutputFileStreamWriter.WriteLine();
		if ((aSequenceDesc.flags & 0x800) > 0)
		{
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$declaresequence" : "$DeclareSequence");
			line += " \"";
			line += aSequenceDesc.theName;
			line += "\"";
			theOutputFileStreamWriter.WriteLine(line);
		}
		else if (aSequenceDesc.theAnimDescIndexes != null || aSequenceDesc.theAnimDescIndexes.Count > 0)
		{
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$sequence " : "$Sequence ");
			line += "\"";
			line += aSequenceDesc.theName;
			line += "\"";
			line += " {";
			theOutputFileStreamWriter.WriteLine(line);
			{
				WriteSequenceOptions(aSequenceDesc);
			}
			line = "}";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	private void WriteSequenceOptions(SourceMdlSequenceDesc aSequenceDesc)
	{
		string line = "";
		SourceMdlAnimationDesc49 impliedAnimDesc = null;
		checked
		{
			int num = aSequenceDesc.theAnimDescIndexes.Count - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceMdlAnimationDesc49 anAnimationDesc = theMdlFileData.theAnimationDescs[aSequenceDesc.theAnimDescIndexes[j]];
				string name = anAnimationDesc.theName;
				line = "\t";
				line += "\"";
				if (Operators.CompareString(name, "", TextCompare: false) == 0 || Operators.CompareString(Conversions.ToString(name[0]), "@", TextCompare: false) == 0)
				{
					impliedAnimDesc = anAnimationDesc;
					anAnimationDesc.theSmdRelativePathFileName = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(anAnimationDesc.theSmdRelativePathFileName, theModelName, anAnimationDesc.theName);
					line += anAnimationDesc.theSmdRelativePathFileName;
				}
				else
				{
					line += name;
				}
				line += "\"";
				theOutputFileStreamWriter.WriteLine(line);
			}
			if (Operators.CompareString(aSequenceDesc.theActivityName, "", TextCompare: false) != 0)
			{
				if (aSequenceDesc.activityWeight == 0)
				{
					line = "\t";
					line += "// The following line is commented-out because compiling shows this error: Activity ACT_IDLE has a zero weight (weights must be integers > 0)";
					theOutputFileStreamWriter.WriteLine(line);
				}
				line = "\t";
				if (aSequenceDesc.activityWeight == 0)
				{
					line += "//";
				}
				line += "activity ";
				line += "\"";
				line += aSequenceDesc.theActivityName;
				line += "\" ";
				line += aSequenceDesc.activityWeight.ToString(StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
			}
			if (aSequenceDesc.theActivityModifiers != null)
			{
				foreach (SourceMdlActivityModifier activityModifier in aSequenceDesc.theActivityModifiers)
				{
					line = "\t";
					line += "activitymodifier \"";
					line += activityModifier.theName;
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
			if (aSequenceDesc.theAnimTags != null)
			{
				foreach (SourceMdlAnimTag animTag in aSequenceDesc.theAnimTags)
				{
					line = "\t";
					line += "animtag \"";
					line += animTag.theName;
					line += "\" ";
					line += animTag.cycle.ToString(StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
			if ((aSequenceDesc.flags & 8) > 0)
			{
				line = "\t";
				line += "autoplay";
				theOutputFileStreamWriter.WriteLine(line);
			}
			WriteSequenceBlendInfo(aSequenceDesc);
			if (aSequenceDesc.groupSize[0] != aSequenceDesc.groupSize[1])
			{
				line = "\t";
				line += "blendwidth ";
				line += aSequenceDesc.groupSize[0].ToString(StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
			}
			WriteSequenceDeltaInfo(aSequenceDesc);
			if (aSequenceDesc.theEvents != null)
			{
				int frameCount = theMdlFileData.theAnimationDescs[aSequenceDesc.theAnimDescIndexes[0]].frameCount;
				int num2 = aSequenceDesc.theEvents.Count - 1;
				for (int i = 0; i <= num2; i++)
				{
					int frameIndex = ((frameCount > 1) ? ((int)Math.Round(aSequenceDesc.theEvents[i].cycle * (double)(frameCount - 1))) : 0);
					line = "\t";
					line += "{ ";
					line += "event ";
					line += aSequenceDesc.theEvents[i].theName;
					line += " ";
					line += frameIndex.ToString(StudioDefaults.InternalNumberFormat);
					if (Operators.CompareString(new string(aSequenceDesc.theEvents[i].options), "", TextCompare: false) != 0)
					{
						line += " \"";
						line += new string(aSequenceDesc.theEvents[i].options).Trim(new char[1]);
						line += "\"";
					}
					line += " }";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
			string valueString = aSequenceDesc.fadeInTime.ToString("0.######", StudioDefaults.InternalNumberFormat);
			line = "\t";
			line += "fadein ";
			line += valueString;
			theOutputFileStreamWriter.WriteLine(line);
			valueString = aSequenceDesc.fadeOutTime.ToString("0.######", StudioDefaults.InternalNumberFormat);
			line = "\t";
			line += "fadeout ";
			line += valueString;
			theOutputFileStreamWriter.WriteLine(line);
			if ((aSequenceDesc.flags & 0x400) > 0)
			{
				line = "\t";
				line += "hidden";
				theOutputFileStreamWriter.WriteLine(line);
			}
			if (aSequenceDesc.theIkLocks != null && theMdlFileData.theIkChains != null)
			{
				int num3 = aSequenceDesc.theIkLocks.Count - 1;
				for (int ikLockIndex = 0; ikLockIndex <= num3; ikLockIndex++)
				{
					SourceMdlIkLock ikLock = aSequenceDesc.theIkLocks[ikLockIndex];
					line = "\t";
					line += "iklock \"";
					line += theMdlFileData.theIkChains[ikLock.chainIndex].theName;
					line += "\"";
					line += " ";
					line += ikLock.posWeight.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += ikLock.localQWeight.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
			WriteKeyValues(aSequenceDesc.theKeyValues, "keyvalues", blankStartingLineIsWritten: false, 1);
			WriteSequenceLayerInfo(aSequenceDesc);
			WriteSequenceNodeInfo(aSequenceDesc);
			if ((aSequenceDesc.flags & 0x80) > 0)
			{
				line = "\t";
				line += "posecycle ";
				line += theMdlFileData.thePoseParamDescs[aSequenceDesc.cyclePoseIndex].theName;
				theOutputFileStreamWriter.WriteLine(line);
			}
			if ((aSequenceDesc.flags & 0x100) > 0)
			{
				line = "\t";
				line += "realtime";
				theOutputFileStreamWriter.WriteLine(line);
			}
			if ((aSequenceDesc.flags & 0x40000) > 0)
			{
				line = "\t";
				line += "rootdriver \"";
				line += theMdlFileData.theBones[aSequenceDesc.rootDriverBoneIndex].theName;
				line += "\"";
				theOutputFileStreamWriter.WriteLine(line);
			}
			if ((aSequenceDesc.flags & 2) > 0)
			{
				line = "\t";
				line += "snap";
				theOutputFileStreamWriter.WriteLine(line);
			}
			if ((aSequenceDesc.flags & 0x20000) > 0)
			{
				line = "\t";
				line += "worldrelative";
				theOutputFileStreamWriter.WriteLine(line);
			}
			if ((aSequenceDesc.flags & 0x4000) > 0)
			{
				line = "\t";
				line += "worldspace";
				theOutputFileStreamWriter.WriteLine(line);
			}
			SourceMdlAnimationDesc49 firstAnimDesc = theMdlFileData.theAnimationDescs[aSequenceDesc.theAnimDescIndexes[0]];
			if (impliedAnimDesc != null)
			{
				WriteAnimationOptions(aSequenceDesc, firstAnimDesc, impliedAnimDesc);
			}
		}
	}

	private void WriteAnimationOptions(SourceMdlSequenceDesc aSequenceDesc, SourceMdlAnimationDesc49 anAnimationDesc, SourceMdlAnimationDesc49 impliedAnimDesc)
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
		if (Operators.CompareString(anAnimationDesc.theCorrectiveAnimationName, "", TextCompare: false) != 0)
		{
			WriteAnimationOrSequenceSubtractOption(anAnimationDesc.theCorrectiveAnimationName);
		}
		WriteCmdListOptions(aSequenceDesc, anAnimationDesc, impliedAnimDesc);
	}

	private void WriteCmdListOptions(SourceMdlSequenceDesc aSequenceDesc, SourceMdlAnimationDesc49 anAnimationDesc, SourceMdlAnimationDesc49 impliedAnimDesc)
	{
		string line = "";
		checked
		{
			if (anAnimationDesc.theIkRules != null)
			{
				int endFrameIndex = anAnimationDesc.frameCount - 1;
				foreach (SourceMdlIkRule anIkRule in anAnimationDesc.theIkRules)
				{
					line = "\t";
					line += "ikrule";
					line += " \"";
					line += theMdlFileData.theIkChains[anIkRule.chain].theName;
					line += "\"";
					if (anIkRule.type == 1)
					{
						line += " ";
						line += "touch";
						line += " \"";
						if (anIkRule.bone >= 0)
						{
							line += theMdlFileData.theBones[anIkRule.bone].theName;
						}
						line += "\"";
					}
					else if (anIkRule.type == 3)
					{
						line += " ";
						line += "footstep";
					}
					else if (anIkRule.type == 4)
					{
						line += " ";
						line += "release";
					}
					else if (anIkRule.type == 5)
					{
						line += " ";
						line += "attachment";
						line += " \"";
						line += anIkRule.theAttachmentName;
						line += "\"";
					}
					else if (anIkRule.type == 6)
					{
						line += " ";
						line += "unlatch";
					}
					bool valueIsWrappedAround = false;
					int tempInteger = (int)Math.Round(anIkRule.contact * (double)endFrameIndex);
					while (tempInteger > endFrameIndex)
					{
						tempInteger -= endFrameIndex;
						valueIsWrappedAround = true;
					}
					line += " contact ";
					line += tempInteger.ToString(StudioDefaults.InternalNumberFormat);
					line += " fakeorigin ";
					line += anIkRule.pos.x.ToString("0.##", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += anIkRule.pos.y.ToString("0.##", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += anIkRule.pos.z.ToString("0.##", StudioDefaults.InternalNumberFormat);
					SourceVector angles = MathModule.ToEulerAngles(anIkRule.q);
					line += " fakerotate ";
					line += angles.x.ToString("0.##", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += angles.y.ToString("0.##", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += angles.z.ToString("0.##", StudioDefaults.InternalNumberFormat);
					line += " floor ";
					line += anIkRule.floor.ToString("0.##", StudioDefaults.InternalNumberFormat);
					line += " height ";
					line += anIkRule.height.ToString("0.##", StudioDefaults.InternalNumberFormat);
					line += " radius ";
					line += anIkRule.radius.ToString("0.##", StudioDefaults.InternalNumberFormat);
					line += " range ";
					tempInteger = (int)Math.Round(anIkRule.influenceStart * (double)endFrameIndex);
					while (tempInteger > endFrameIndex)
					{
						tempInteger -= endFrameIndex;
						valueIsWrappedAround = true;
					}
					line += tempInteger.ToString(StudioDefaults.InternalNumberFormat);
					line += " ";
					tempInteger = (int)Math.Round(anIkRule.influencePeak * (double)endFrameIndex);
					while (tempInteger > endFrameIndex)
					{
						tempInteger -= endFrameIndex;
						valueIsWrappedAround = true;
					}
					line += tempInteger.ToString(StudioDefaults.InternalNumberFormat);
					line += " ";
					tempInteger = (int)Math.Round(anIkRule.influenceTail * (double)endFrameIndex);
					while (tempInteger > endFrameIndex)
					{
						tempInteger -= endFrameIndex;
						valueIsWrappedAround = true;
					}
					line += tempInteger.ToString(StudioDefaults.InternalNumberFormat);
					line += " ";
					tempInteger = (int)Math.Round(anIkRule.influenceEnd * (double)endFrameIndex);
					while (tempInteger > endFrameIndex)
					{
						tempInteger -= endFrameIndex;
						valueIsWrappedAround = true;
					}
					line += tempInteger.ToString(StudioDefaults.InternalNumberFormat);
					line += " target ";
					line += anIkRule.slot.ToString(StudioDefaults.InternalNumberFormat);
					if (aSequenceDesc != null)
					{
						if (valueIsWrappedAround)
						{
							line += " usesequence ";
						}
						else if (anAnimationDesc.theMovements != null && anAnimationDesc.theMovements.Count > 0)
						{
							line += " usesequence ";
						}
						else if (aSequenceDesc.theAutoLayers != null && aSequenceDesc.theAutoLayers.Count > 0)
						{
							int num = aSequenceDesc.theAutoLayers.Count - 1;
							for (int j = 0; j <= num; j++)
							{
								SourceMdlAutoLayer layer = aSequenceDesc.theAutoLayers[j];
								SourceMdlSequenceDesc otherSequence = theMdlFileData.theSequenceDescs[layer.sequenceIndex];
								int num2 = aSequenceDesc.theAnimDescIndexes.Count - 1;
								for (int k = 0; k <= num2; k++)
								{
									SourceMdlAnimationDesc49 otherAnimationDesc = theMdlFileData.theAnimationDescs[otherSequence.theAnimDescIndexes[k]];
									if (otherAnimationDesc.frameCount > anAnimationDesc.frameCount)
									{
										line += " usesequence ";
										j = aSequenceDesc.theAutoLayers.Count;
										break;
									}
								}
							}
						}
					}
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
			if (impliedAnimDesc == null)
			{
				WriteCmdListLocalHierarchyOption(anAnimationDesc);
			}
			else
			{
				WriteCmdListLocalHierarchyOption(impliedAnimDesc);
			}
			if (anAnimationDesc.theMovements != null && anAnimationDesc.theMovements.Count > 0)
			{
				foreach (SourceMdlMovement aMovement in anAnimationDesc.theMovements)
				{
					line = "\t";
					line += "walkframe";
					line += " ";
					line += aMovement.endframeIndex;
					if ((aMovement.motionFlags & 0x40) > 0)
					{
						line += " ";
						line += "LX";
					}
					if ((aMovement.motionFlags & 0x80) > 0)
					{
						line += " ";
						line += "LY";
					}
					if ((aMovement.motionFlags & 0x100) > 0)
					{
						line += " ";
						line += "LZ";
					}
					if ((aMovement.motionFlags & 0x200) > 0)
					{
						line += " ";
						line += "LXR";
					}
					if ((aMovement.motionFlags & 0x400) > 0)
					{
						line += " ";
						line += "LYR";
					}
					if ((aMovement.motionFlags & 0x800) > 0)
					{
						line += " ";
						line += "LZR";
					}
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
			SourceMdlSequenceDesc aSeqDesc = null;
			if (aSequenceDesc == null)
			{
				if (anAnimationDesc.theAnimIsLinkedToSequence)
				{
					aSeqDesc = anAnimationDesc.theLinkedSequences[0];
				}
			}
			else
			{
				aSeqDesc = aSequenceDesc;
			}
			if (aSeqDesc != null && aSeqDesc.theWeightListIndex > -1)
			{
				WriteSequenceWeightListLine(aSeqDesc);
			}
		}
	}

	private void WriteSequenceWeightListLine(SourceMdlSequenceDesc aSeqDesc)
	{
		string line = "";
		line = "\t";
		line += "weightlist ";
		line += "\"";
		line += theMdlFileData.theWeightLists[aSeqDesc.theWeightListIndex].theName;
		line += "\"";
		theOutputFileStreamWriter.WriteLine(line);
	}

	private void WriteSequenceBlendInfo(SourceMdlSequenceDesc aSeqDesc)
	{
		string line = "";
		int i = 0;
		do
		{
			if (aSeqDesc.paramIndex[i] != -1)
			{
				line = "\t";
				line += "blend ";
				line += "\"";
				line += theMdlFileData.thePoseParamDescs[aSeqDesc.paramIndex[i]].theName;
				line += "\"";
				line += " ";
				line += aSeqDesc.paramStart[i].ToString("0.######", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += aSeqDesc.paramEnd[i].ToString("0.######", StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
			}
			i = checked(i + 1);
		}
		while (i <= 1);
	}

	private void WriteSequenceDeltaInfo(SourceMdlSequenceDesc aSequenceDesc)
	{
		string line = "";
		if ((aSequenceDesc.flags & 4) > 0)
		{
			if ((aSequenceDesc.flags & 0x10) > 0)
			{
				line = "\t";
				line += "delta";
				theOutputFileStreamWriter.WriteLine(line);
			}
			else
			{
				line = "\t";
				line += "predelta";
				theOutputFileStreamWriter.WriteLine(line);
			}
			if (Operators.CompareString(aSequenceDesc.theCorrectiveAnimationName, "", TextCompare: false) != 0)
			{
				WriteAnimationOrSequenceSubtractOption(aSequenceDesc.theCorrectiveAnimationName);
			}
		}
	}

	private void WriteAnimationOrSequenceSubtractOption(string anAnimationOrSequenceName)
	{
		string line = "";
		line = "\t";
		line += "// Crowbar writes this subtract option to prevent jigglebone and poseparameter problems when delta sequences are recompiled.";
		theOutputFileStreamWriter.WriteLine(line);
		line = "\t";
		line += "subtract";
		line += " \"";
		line += anAnimationOrSequenceName;
		line += "\" ";
		line += "0";
		theOutputFileStreamWriter.WriteLine(line);
	}

	private void WriteSequenceLayerInfo(SourceMdlSequenceDesc aSeqDesc)
	{
		if (aSeqDesc.autoLayerCount <= 0)
		{
			return;
		}
		string line = "";
		checked
		{
			int num = aSeqDesc.theAutoLayers.Count - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceMdlAutoLayer layer = aSeqDesc.theAutoLayers[j];
				string otherSequenceName = theMdlFileData.theSequenceDescs[layer.sequenceIndex].theName;
				if (layer.flags == 0 && layer.influenceStart == layer.influenceEnd)
				{
					line = "\t";
					line += "addlayer ";
					line += "\"";
					line += otherSequenceName;
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
					continue;
				}
				line = "\t";
				line += "blendlayer ";
				line += "\"";
				line += otherSequenceName;
				line += "\"";
				SourceMdlAnimationDesc49 anAnimationDesc = theMdlFileData.theAnimationDescs[aSeqDesc.theAnimDescIndexes[0]];
				int endFrameIndex = anAnimationDesc.frameCount - 1;
				string influenceStartText;
				string influencePeakText;
				string influenceTailText;
				string influenceEndText;
				if ((layer.flags & 0x4000) == 0)
				{
					influenceStartText = (layer.influenceStart * (double)endFrameIndex).ToString("0", StudioDefaults.InternalNumberFormat);
					influencePeakText = (layer.influencePeak * (double)endFrameIndex).ToString("0", StudioDefaults.InternalNumberFormat);
					influenceTailText = (layer.influenceTail * (double)endFrameIndex).ToString("0", StudioDefaults.InternalNumberFormat);
					influenceEndText = (layer.influenceEnd * (double)endFrameIndex).ToString("0", StudioDefaults.InternalNumberFormat);
				}
				else
				{
					influenceStartText = layer.influenceStart.ToString("0.######", StudioDefaults.InternalNumberFormat);
					influencePeakText = layer.influencePeak.ToString("0.######", StudioDefaults.InternalNumberFormat);
					influenceTailText = layer.influenceTail.ToString("0.######", StudioDefaults.InternalNumberFormat);
					influenceEndText = layer.influenceEnd.ToString("0.######", StudioDefaults.InternalNumberFormat);
				}
				line += " ";
				line += influenceStartText;
				line += " ";
				line += influencePeakText;
				line += " ";
				line += influenceTailText;
				line += " ";
				line += influenceEndText;
				if ((layer.flags & 0x80) > 0)
				{
					line += " xfade";
				}
				if ((layer.flags & 0x40) > 0)
				{
					line += " spline";
				}
				if ((layer.flags & 0x200) > 0)
				{
					line += " noblend";
				}
				if ((layer.flags & 0x4000) > 0 && theMdlFileData.thePoseParamDescs != null && theMdlFileData.thePoseParamDescs.Count > layer.poseIndex)
				{
					line += " poseparameter";
					line += " ";
					line += theMdlFileData.thePoseParamDescs[layer.poseIndex].theName;
				}
				if ((layer.flags & 0x1000) > 0)
				{
					line += " local";
				}
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
	}

	private void WriteSequenceNodeInfo(SourceMdlSequenceDesc aSeqDesc)
	{
		string line = "";
		checked
		{
			if (aSeqDesc.localEntryNodeIndex > 0)
			{
				if (aSeqDesc.localEntryNodeIndex == aSeqDesc.localExitNodeIndex)
				{
					line = "\t";
					line += "node";
					line += " \"";
					line += theMdlFileData.theLocalNodeNames[aSeqDesc.localEntryNodeIndex - 1];
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
				else if ((aSeqDesc.nodeFlags & 1) == 0)
				{
					line = "\t";
					line += "transition";
					line += " \"";
					line += theMdlFileData.theLocalNodeNames[aSeqDesc.localEntryNodeIndex - 1];
					line += "\" \"";
					line += theMdlFileData.theLocalNodeNames[aSeqDesc.localExitNodeIndex - 1];
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
				else
				{
					line = "\t";
					line += "rtransition";
					line += " \"";
					line += theMdlFileData.theLocalNodeNames[aSeqDesc.localEntryNodeIndex - 1];
					line += "\" \"";
					line += theMdlFileData.theLocalNodeNames[aSeqDesc.localExitNodeIndex - 1];
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	private void WriteCmdListLocalHierarchyOption(SourceMdlAnimationDesc49 anAnimationDesc)
	{
		string line = "";
		if (anAnimationDesc.theLocalHierarchies == null)
		{
			return;
		}
		checked
		{
			int num = anAnimationDesc.theLocalHierarchies.Count - 1;
			for (int hierarchyIndex = 0; hierarchyIndex <= num; hierarchyIndex++)
			{
				SourceMdlLocalHierarchy aLocalHierarchy = anAnimationDesc.theLocalHierarchies[hierarchyIndex];
				int frameCount = anAnimationDesc.frameCount;
				double startInfluence = aLocalHierarchy.startInfluence * (float)(frameCount - 1);
				double peakInfluence = aLocalHierarchy.peakInfluence * (float)(frameCount - 1);
				double tailInfluence = aLocalHierarchy.tailInfluence * (float)(frameCount - 1);
				double endInfluence = aLocalHierarchy.endInfluence * (float)(frameCount - 1);
				line = "\t";
				line += "localhierarchy";
				line += " \"";
				line += theMdlFileData.theBones[aLocalHierarchy.boneIndex].theName;
				line += "\"";
				line += " \"";
				if (aLocalHierarchy.boneNewParentIndex >= 0 && aLocalHierarchy.boneNewParentIndex < theMdlFileData.theBones.Count)
				{
					line += theMdlFileData.theBones[aLocalHierarchy.boneNewParentIndex].theName;
				}
				line += "\"";
				line += " range ";
				line += startInfluence.ToString("0.######", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += peakInfluence.ToString("0.######", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += tailInfluence.ToString("0.######", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += endInfluence.ToString("0.######", StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
	}

	private void WriteIkChainCommand()
	{
		string line = "";
		checked
		{
			if (theMdlFileData.theIkChains != null)
			{
				line = "";
				theOutputFileStreamWriter.WriteLine(line);
				int num = theMdlFileData.theIkChains.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					int boneIndex = theMdlFileData.theIkChains[i].theLinks[theMdlFileData.theIkChains[i].theLinks.Count - 1].boneIndex;
					double offsetX = Math.Round(theMdlFileData.theIkChains[i].theLinks[0].idealBendingDirection.x, 3);
					double offsetY = Math.Round(theMdlFileData.theIkChains[i].theLinks[0].idealBendingDirection.y, 3);
					double offsetZ = Math.Round(theMdlFileData.theIkChains[i].theLinks[0].idealBendingDirection.z, 3);
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$ikchain \"" : "$IKChain \"");
					line += theMdlFileData.theIkChains[i].theName;
					line += "\" \"";
					line += theMdlFileData.theBones[boneIndex].theName;
					line += "\" knee ";
					line += offsetX.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += offsetY.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += offsetZ.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	private void WriteIkAutoPlayLockCommand()
	{
		string line = "";
		checked
		{
			if (theMdlFileData.theIkLocks != null)
			{
				line = "";
				theOutputFileStreamWriter.WriteLine(line);
				int num = theMdlFileData.theIkLocks.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					SourceMdlIkLock ikLock = theMdlFileData.theIkLocks[i];
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$ikautoplaylock \"" : "$IKAutoPlayLock \"");
					line += theMdlFileData.theIkChains[ikLock.chainIndex].theName;
					line += "\"";
					line += " ";
					line += ikLock.posWeight.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += ikLock.localQWeight.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	private void WriteBoneSaveFrameCommand()
	{
		string line = "";
		checked
		{
			if (theMdlFileData.theBones == null)
			{
				return;
			}
			bool emptyLineIsAlreadyWritten = false;
			int num = theMdlFileData.theBones.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlBone aBone = theMdlFileData.theBones[i];
				if ((aBone.flags & 0x200000) > 0 || (aBone.flags & 0x400000) > 0)
				{
					if (!emptyLineIsAlreadyWritten)
					{
						line = "";
						theOutputFileStreamWriter.WriteLine(line);
						emptyLineIsAlreadyWritten = true;
					}
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$bonesaveframe " : "$BoneSaveFrame ");
					line += "\"";
					line += aBone.theName;
					line += "\"";
					if ((aBone.flags & 0x200000) > 0)
					{
						line += " ";
						line += "position";
					}
					if ((aBone.flags & 0x400000) > 0)
					{
						line += " ";
						line += "rotation";
					}
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	public void WriteGroupCollision()
	{
		WriteCollisionModelOrCollisionJointsCommand();
		WriteCollisionTextCommand();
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
					double xFrictionValue = aConstraint.theXFriction * 5f;
					double yFrictionValue = aConstraint.theYFriction * 5f;
					double zFrictionValue = aConstraint.theZFriction * 5f;
					line = "\t";
					line += "$jointconstrain \"";
					line += aSourcePhysCollisionModel.theName;
					line += "\" x limit ";
					line += aConstraint.theXMin.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aConstraint.theXMax.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += xFrictionValue.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "$jointconstrain \"";
					line += aSourcePhysCollisionModel.theName;
					line += "\" y limit ";
					line += aConstraint.theYMin.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aConstraint.theYMax.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += yFrictionValue.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "$jointconstrain \"";
					line += aSourcePhysCollisionModel.theName;
					line += "\" z limit ";
					line += aConstraint.theZMin.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aConstraint.theZMax.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += zFrictionValue.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
			if (!thePhyFileData.theSourcePhySelfCollides)
			{
				line = "\t";
				line += "$noselfcollisions";
				theOutputFileStreamWriter.WriteLine(line);
			}
			else
			{
				if (thePhyFileData.theSourcePhyCollisionPairs.Count <= 0)
				{
					return;
				}
				theOutputFileStreamWriter.WriteLine();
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

	public void WriteGroupBone()
	{
		WriteDefineBoneCommand();
		WriteBoneMergeCommand();
		WriteLimitRotationCommand();
		WriteWorldAlignCommand();
		WriteProceduralBonesCommand();
		WriteJiggleBoneCommand();
	}

	private void WriteDefineBoneCommand()
	{
		if (!StudioDefaults.DecompileQcIncludeDefineBoneLinesIsChecked)
		{
			return;
		}
		string line = "";
		checked
		{
			if (theMdlFileData.theBones != null)
			{
				SourceVector aFixupPosition = new SourceVector();
				SourceVector aFixupRotation = new SourceVector();
				if (theMdlFileData.theBones.Count > 0)
				{
					theOutputFileStreamWriter.WriteLine();
				}
				int num = theMdlFileData.theBones.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					SourceMdlBone aBone = theMdlFileData.theBones[i];
					string aParentBoneName = ((aBone.parentBoneIndex != -1) ? theMdlFileData.theBones[aBone.parentBoneIndex].theName : "");
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$definebone " : "$DefineBone ");
					line += "\"";
					line += aBone.theName;
					line += "\"";
					line += " ";
					line += "\"";
					line += aParentBoneName;
					line += "\"";
					line += " ";
					line += aBone.position.x.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aBone.position.y.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aBone.position.z.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += MathModule.RadiansToDegrees(aBone.rotation.y).ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += MathModule.RadiansToDegrees(aBone.rotation.z).ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += MathModule.RadiansToDegrees(aBone.rotation.x).ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aFixupPosition.x.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aFixupPosition.y.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aFixupPosition.z.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aFixupRotation.x.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aFixupRotation.y.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aFixupRotation.z.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	private void WriteProceduralBonesCommand()
	{
		if (theMdlFileData.theProceduralBonesCommandIsUsed)
		{
			theOutputFileStreamWriter.WriteLine();
			string line = "";
			line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? (line + "$proceduralbones ") : (line + "$ProceduralBones "));
			line += "\"";
			line += SourceFileNamesModule.GetVrdFileName(theModelName);
			line += "\"";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	private void WriteLimitRotationCommand()
	{
		string line = "";
		if (theMdlFileData.theBones == null)
		{
			return;
		}
		bool emptyLineIsAlreadyWritten = false;
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlBone aBone = theMdlFileData.theBones[i];
				if ((aBone.flags & 0x100000) > 0)
				{
					if (!emptyLineIsAlreadyWritten)
					{
						theOutputFileStreamWriter.WriteLine();
						emptyLineIsAlreadyWritten = true;
					}
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$limitrotation " : "$LimitRotation ");
					line += "\"";
					line += aBone.theName;
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	private void WriteBoneMergeCommand()
	{
		string line = "";
		if (theMdlFileData.theBones == null)
		{
			return;
		}
		bool emptyLineIsAlreadyWritten = false;
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlBone aBone = theMdlFileData.theBones[i];
				if ((aBone.flags & 0x40000) > 0)
				{
					if (!emptyLineIsAlreadyWritten)
					{
						theOutputFileStreamWriter.WriteLine();
						emptyLineIsAlreadyWritten = true;
					}
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$bonemerge " : "$BoneMerge ");
					line += "\"";
					line += aBone.theName;
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	private void WriteWorldAlignCommand()
	{
		string line = "";
		if (theMdlFileData.theBones == null)
		{
			return;
		}
		bool emptyLineIsAlreadyWritten = false;
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlBone aBone = theMdlFileData.theBones[i];
				if ((aBone.flags & 0x20) > 0)
				{
					if (!emptyLineIsAlreadyWritten)
					{
						theOutputFileStreamWriter.WriteLine();
						emptyLineIsAlreadyWritten = true;
					}
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$worldalign " : "$WorldAlign ");
					line += "\"";
					line += aBone.theName;
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	private void WriteJiggleBoneCommand()
	{
		if (theMdlFileData.theBones == null)
		{
			return;
		}
		string line = "";
		line = "";
		theOutputFileStreamWriter.WriteLine(line);
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlBone aBone = theMdlFileData.theBones[i];
				if (aBone.proceduralRuleType != 5 || aBone.proceduralRuleOffset == 0)
				{
					continue;
				}
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$jigglebone " : "$JiggleBone ");
				line += "\"";
				line += aBone.theName;
				line += "\"";
				theOutputFileStreamWriter.WriteLine(line);
				line = "{";
				theOutputFileStreamWriter.WriteLine(line);
				if ((aBone.theJiggleBone.flags & 1) > 0)
				{
					line = "\t";
					line += "is_flexible";
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "{";
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "length ";
					line += aBone.theJiggleBone.length.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "tip_mass ";
					line += aBone.theJiggleBone.tipMass.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "pitch_stiffness ";
					line += aBone.theJiggleBone.pitchStiffness.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "pitch_damping ";
					line += aBone.theJiggleBone.pitchDamping.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "yaw_stiffness ";
					line += aBone.theJiggleBone.yawStiffness.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "yaw_damping ";
					line += aBone.theJiggleBone.yawDamping.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					if ((aBone.theJiggleBone.flags & 0x20) == 0)
					{
						line = "\t";
						line += "\t";
						line += "allow_length_flex";
						theOutputFileStreamWriter.WriteLine(line);
					}
					line = "\t";
					line += "\t";
					line += "along_stiffness ";
					line += aBone.theJiggleBone.alongStiffness.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "along_damping ";
					line += aBone.theJiggleBone.alongDamping.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					WriteJiggleBoneConstraints(aBone);
					line = "\t";
					line += "}";
					theOutputFileStreamWriter.WriteLine(line);
				}
				if ((aBone.theJiggleBone.flags & 2) > 0)
				{
					line = "\t";
					line += "is_rigid";
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "{";
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "length ";
					line += aBone.theJiggleBone.length.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "tip_mass ";
					line += aBone.theJiggleBone.tipMass.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					WriteJiggleBoneConstraints(aBone);
					line = "\t";
					line += "}";
					theOutputFileStreamWriter.WriteLine(line);
				}
				if ((aBone.theJiggleBone.flags & 0x40) > 0)
				{
					line = "\t";
					line += "has_base_spring";
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "{";
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "base_mass ";
					line += aBone.theJiggleBone.baseMass.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "stiffness ";
					line += aBone.theJiggleBone.baseStiffness.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "damping ";
					line += aBone.theJiggleBone.baseDamping.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "left_constraint ";
					line += aBone.theJiggleBone.baseMinLeft.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aBone.theJiggleBone.baseMaxLeft.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "left_friction ";
					line += aBone.theJiggleBone.baseLeftFriction.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "up_constraint ";
					line += aBone.theJiggleBone.baseMinUp.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aBone.theJiggleBone.baseMaxUp.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "up_friction ";
					line += aBone.theJiggleBone.baseUpFriction.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "forward_constraint ";
					line += aBone.theJiggleBone.baseMinForward.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aBone.theJiggleBone.baseMaxForward.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "forward_friction ";
					line += aBone.theJiggleBone.baseForwardFriction.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "}";
					theOutputFileStreamWriter.WriteLine(line);
				}
				if ((aBone.theJiggleBone.flags & 0x80) > 0)
				{
					line = "\t";
					line += "is_boing";
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "{";
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "impact_speed ";
					line += aBone.theJiggleBone.boingImpactSpeed.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "impact_angle ";
					line += MathModule.RadiansToDegrees(Math.Acos(aBone.theJiggleBone.boingImpactAngle)).ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "damping_rate ";
					line += aBone.theJiggleBone.boingDampingRate.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "frequency ";
					line += aBone.theJiggleBone.boingFrequency.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "\t";
					line += "amplitude ";
					line += aBone.theJiggleBone.boingAmplitude.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "\t";
					line += "}";
					theOutputFileStreamWriter.WriteLine(line);
				}
				line = "}";
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
	}

	private void WriteJiggleBoneConstraints(SourceMdlBone aBone)
	{
		string line = "";
		if ((aBone.theJiggleBone.flags & 8) > 0)
		{
			line = "\t";
			line += "\t";
			line += "pitch_constraint ";
			line += MathModule.RadiansToDegrees(aBone.theJiggleBone.minPitch).ToString("0.######", StudioDefaults.InternalNumberFormat);
			line += " ";
			line += MathModule.RadiansToDegrees(aBone.theJiggleBone.maxPitch).ToString("0.######", StudioDefaults.InternalNumberFormat);
			theOutputFileStreamWriter.WriteLine(line);
			line = "\t";
			line += "\t";
			line += "pitch_friction ";
			line += aBone.theJiggleBone.pitchFriction.ToString("0.######", StudioDefaults.InternalNumberFormat);
			theOutputFileStreamWriter.WriteLine(line);
			line = "\t";
			line += "\t";
			line += "pitch_bounce ";
			line += aBone.theJiggleBone.pitchBounce.ToString("0.######", StudioDefaults.InternalNumberFormat);
			theOutputFileStreamWriter.WriteLine(line);
		}
		if ((aBone.theJiggleBone.flags & 4) > 0)
		{
			line = "\t";
			line += "\t";
			line += "yaw_constraint ";
			line += MathModule.RadiansToDegrees(aBone.theJiggleBone.minYaw).ToString("0.######", StudioDefaults.InternalNumberFormat);
			line += " ";
			line += MathModule.RadiansToDegrees(aBone.theJiggleBone.maxYaw).ToString("0.######", StudioDefaults.InternalNumberFormat);
			theOutputFileStreamWriter.WriteLine(line);
			line = "\t";
			line += "\t";
			line += "yaw_friction ";
			line += aBone.theJiggleBone.yawFriction.ToString("0.######", StudioDefaults.InternalNumberFormat);
			theOutputFileStreamWriter.WriteLine(line);
			line = "\t";
			line += "\t";
			line += "yaw_bounce ";
			line += aBone.theJiggleBone.yawBounce.ToString("0.######", StudioDefaults.InternalNumberFormat);
			theOutputFileStreamWriter.WriteLine(line);
		}
		if ((aBone.theJiggleBone.flags & 0x10) > 0)
		{
			line = "\t";
			line += "\t";
			line += "angle_constraint ";
			line += MathModule.RadiansToDegrees(aBone.theJiggleBone.angleLimit).ToString("0.######", StudioDefaults.InternalNumberFormat);
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteGroupBox()
	{
		WriteCBoxCommand();
		WriteBBoxCommand();
		if (theMdlFileData.theHitboxSets != null)
		{
			if (theMdlFileData.version <= 10)
			{
				bool skipBoneInBBoxCommandWasUsed = false;
				theOutputFileStreamWriter.WriteLine();
				WriteHBoxCommands(theMdlFileData.theHitboxSets[0].theHitboxes, "", "", ref skipBoneInBBoxCommandWasUsed);
			}
			else
			{
				WriteHBoxRelatedCommands();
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

	private void WriteHBoxRelatedCommands()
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
				SourceMdlHitboxSet aHitboxSet = theMdlFileData.theHitboxSets[i];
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

	private void WriteHBoxCommands(List<SourceMdlHitbox> theHitboxes, string commentTag, string hitboxSetName, ref bool theSkipBoneInBBoxCommandWasUsed)
	{
		string line = "";
		checked
		{
			int num = theHitboxes.Count - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceMdlHitbox aHitbox = theHitboxes[j];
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
				if (theMdlFileData.version >= 49 && aHitbox.unknown != 0.0)
				{
					line += " ";
					line += aHitbox.boundingBoxPitchYawRoll.z.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aHitbox.boundingBoxPitchYawRoll.x.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aHitbox.boundingBoxPitchYawRoll.y.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aHitbox.unknown.ToString("0.######", StudioDefaults.InternalNumberFormat);
				}
				if (aHitbox.nameOffset != 0 && Operators.CompareString(aHitbox.theName, "", TextCompare: false) != 0)
				{
					line += " ";
					line += "\"";
					line += aHitbox.theName;
					line += "\"";
				}
				theOutputFileStreamWriter.WriteLine(commentTag + line);
				if (!theSkipBoneInBBoxCommandWasUsed && (aHitbox.boundingBoxMin.x > 0.0 || aHitbox.boundingBoxMin.y > 0.0 || aHitbox.boundingBoxMin.z > 0.0 || aHitbox.boundingBoxMax.x < 0.0 || aHitbox.boundingBoxMax.y < 0.0 || aHitbox.boundingBoxMax.z < 0.0))
				{
					theSkipBoneInBBoxCommandWasUsed = true;
				}
			}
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
				SourceMdlBodyPart aBodyPart = theMdlFileData.theBodyParts[bodyPartIndex];
				if (aBodyPart.theModelCommandIsUsed)
				{
					WriteModelCommand(aBodyPart);
					continue;
				}
				SourceVtxBodyPart07 aVtxBodyPart = ((theVtxFileData == null || theVtxFileData.theVtxBodyParts == null || theVtxFileData.theVtxBodyParts.Count <= 0) ? null : theVtxFileData.theVtxBodyParts[bodyPartIndex]);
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
						SourceMdlModel aBodyModel = aBodyPart.theModels[modelIndex];
						SourceVtxModel07 aVtxModel = ((aVtxBodyPart == null || aVtxBodyPart.theVtxModels == null || aVtxBodyPart.theVtxModels.Count <= 0) ? null : aVtxBodyPart.theVtxModels[modelIndex]);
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

	public void WriteBodyGroupPresetCommand()
	{
		if (theMdlFileData.theBodygroupPresets == null || theMdlFileData.theBodygroupPresets.Count <= 0)
		{
			return;
		}
		string line = "";
		checked
		{
			foreach (SourceMdlBodygroupPreset aBodyGroupPreset in theMdlFileData.theBodygroupPresets)
			{
				line = "";
				theOutputFileStreamWriter.WriteLine(line);
				line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$bodygrouppreset" : "$BodyGroupPreset");
				line += " \"";
				line += aBodyGroupPreset.theName;
				line += "\"";
				theOutputFileStreamWriter.WriteLine(line);
				line = "{";
				theOutputFileStreamWriter.WriteLine(line);
				int accumMask = aBodyGroupPreset.mask;
				int accumValue = aBodyGroupPreset.value;
				List<string> bodyGroupPresetLines = new List<string>();
				int num = theMdlFileData.theBodyParts.Count - 1;
				for (int bodyPartIndex = num; bodyPartIndex >= 0; bodyPartIndex += -1)
				{
					SourceMdlBodyPart aBodyPart = theMdlFileData.theBodyParts[bodyPartIndex];
					int currentBodyModelValue = 0;
					if (aBodyPart.modelCount > 1 && accumMask >= aBodyPart.@base)
					{
						accumMask -= aBodyPart.@base;
						while (accumValue >= aBodyPart.@base)
						{
							currentBodyModelValue++;
							accumValue -= aBodyPart.@base;
						}
						line = "\t";
						line += "\"";
						line += aBodyPart.theName;
						line += "\" ";
						line += currentBodyModelValue.ToString(StudioDefaults.InternalNumberFormat);
						bodyGroupPresetLines.Add(line);
					}
				}
				int num2 = bodyGroupPresetLines.Count - 1;
				for (int bodyGroupPresetLineIndex = num2; bodyGroupPresetLineIndex >= 0; bodyGroupPresetLineIndex += -1)
				{
					line = bodyGroupPresetLines[bodyGroupPresetLineIndex];
					theOutputFileStreamWriter.WriteLine(line);
				}
				line = "}";
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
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
					SourceMdlBoneController boneController = theMdlFileData.theBoneControllers[i];
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$controller " : "$Controller ");
					line += boneController.inputField.ToString(StudioDefaults.InternalNumberFormat);
					line += " \"";
					line += theMdlFileData.theBones[boneController.boneIndex].theName;
					line += "\" ";
					line += boneController.TypeName;
					line += " ";
					line += boneController.startBlah.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += boneController.endBlah.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	public void WriteScreenAlignCommand()
	{
		string line = "";
		checked
		{
			if (theMdlFileData.theBones == null)
			{
				return;
			}
			bool emptyLineIsAlreadyWritten = false;
			int num = theMdlFileData.theBones.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlBone aBone = theMdlFileData.theBones[i];
				if ((aBone.flags & 8) > 0)
				{
					if (!emptyLineIsAlreadyWritten)
					{
						theOutputFileStreamWriter.WriteLine();
						emptyLineIsAlreadyWritten = true;
					}
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$screenalign " : "$ScreenAlign ");
					line += aBone.theName;
					line += " \"sphere\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
				else if ((aBone.flags & 0x10) > 0)
				{
					if (!emptyLineIsAlreadyWritten)
					{
						theOutputFileStreamWriter.WriteLine();
						emptyLineIsAlreadyWritten = true;
					}
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$screenalign " : "$ScreenAlign ");
					line += aBone.theName;
					line += " \"cylinder\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}

	public void WriteKeyValues(string keyValuesText, string commandOrOptionText, bool blankStartingLineIsWritten = true, int indentCount = 0)
	{
		string line = "";
		string startText = "mdlkeyvalue\n";
		string startText2 = "\"mdlkeyvalue\"";
		{
			if (keyValuesText != null && keyValuesText.Length > 0)
			{
				if (blankStartingLineIsWritten)
				{
					line = "";
					theOutputFileStreamWriter.WriteLine(line);
				}
				string indentText = "";
				for (int j = 1; j <= indentCount; j = checked(j + 1))
				{
					indentText += "\t";
				}
				line = indentText;
				line += commandOrOptionText;
				theOutputFileStreamWriter.WriteLine(line);
				keyValuesText = keyValuesText.TrimStart(new char[0]);
				string text;
				if (keyValuesText.StartsWith(startText))
				{
					text = keyValuesText.Remove(0, startText.Length);
				}
				else
				{
					text = ((!keyValuesText.StartsWith(startText2)) ? keyValuesText : keyValuesText.Remove(0, startText2.Length));
				}
				text = text.TrimStart(new char[0]);
				if (Operators.CompareString(Conversions.ToString(text[0]), "{", TextCompare: false) != 0)
				{
					text = "{" + text;
					text += "}\n";
				}
				WriteTextLines(text, indentCount);
			}
		}
	}

	private void WriteTextLines(string text, int indentCount)
	{
		string line = "";
		string untrimmedSectionName = "";
		string sectionName = "";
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
						untrimmedSectionName = text.Substring(startIndex, i - startIndex);
						sectionName = untrimmedSectionName.Trim();
						if ((Operators.CompareString(sectionName, "qc_path", TextCompare: false) == 0) | (Operators.CompareString(sectionName, "animset_version 2 qc_path", TextCompare: false) == 0))
						{
							line = "// CSGO compiler adds the " + sectionName + " keyvalue section automatically.";
							theOutputFileStreamWriter.WriteLine(line);
							line = "//" + indentText;
						}
						else
						{
							sectionName = "";
							line = indentText;
						}
						line += untrimmedSectionName;
						theOutputFileStreamWriter.WriteLine(line);
					}
					line = ((Operators.CompareString(sectionName, "", TextCompare: false) == 0) ? indentText : ("//" + indentText));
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
							line = ((Operators.CompareString(sectionName, "", TextCompare: false) == 0) ? indentText : ("//" + indentText));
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
					if (Operators.CompareString(sectionName, "", TextCompare: false) != 0)
					{
						line = "//" + indentText;
						sectionName = "";
					}
					else
					{
						line = indentText;
					}
					line += "}";
					theOutputFileStreamWriter.WriteLine(line);
					startIndex = i + 1;
					lineQuoteCount = 0;
				}
				else if (Operators.CompareString(Conversions.ToString(textChar), "\"", TextCompare: false) == 0)
				{
					lineQuoteCount++;
					switch (lineQuoteCount)
					{
					case 2:
						if (i > startIndex)
						{
							line = ((Operators.CompareString(sectionName, "", TextCompare: false) == 0) ? indentText : ("//" + indentText));
							line += text.Substring(startIndex, i - startIndex + 1).Trim();
							theOutputFileStreamWriter.Write(line);
						}
						startIndex = i + 1;
						break;
					case 4:
						if (i > startIndex)
						{
							line = " ";
							line += text.Substring(startIndex, i - startIndex + 1).Trim();
							theOutputFileStreamWriter.WriteLine(line);
						}
						startIndex = i + 1;
						lineQuoteCount = 0;
						break;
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

	public void WriteQciDeclareSequenceLines()
	{
		checked
		{
			if (theMdlFileData.theSequenceDescs != null)
			{
				string line = "";
				theOutputFileStreamWriter.WriteLine();
				int num = theMdlFileData.theSequenceDescs.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					SourceMdlSequenceDesc aSequenceDesc = theMdlFileData.theSequenceDescs[i];
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$declaresequence" : "$DeclareSequence");
					line += " \"";
					line += aSequenceDesc.theName;
					line += "\"";
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}
}

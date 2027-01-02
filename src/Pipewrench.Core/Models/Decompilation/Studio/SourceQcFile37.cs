#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceQcFile37 : SourceQcFile
{
	public delegate void WriteGroupDelegate();

	private StreamWriter theOutputFileStreamWriter;

	private SourceMdlFileData37 theMdlFileData;

	private SourcePhyFileData thePhyFileData;

	private SourceVtxFileData06 theVtxFileData;

	private string theModelName;

	private string theOutputPath;

	private string theOutputFileNameWithoutExtension;

	private SourceMdlBodyPart37 theBodyPartForFlexWriting;

	public SourceQcFile37(StreamWriter outputFileStream, string outputPathFileName, SourceMdlFileData37 mdlFileData, SourcePhyFileData phyFileData, SourceVtxFileData06 vtxFileData, string modelName)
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

	public void WriteModelCommand(SourceMdlBodyPart37 aBodyPart)
	{
		string line = "";
		List<string> eyeballNames = new List<string>();
		SourceMdlModel37 aBodyModel = aBodyPart.theModels[0];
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
		WriteEyeballLines(ref eyeballNames);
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

	private void WriteEyeballLines(ref List<string> eyeballNames)
	{
		string line = "";
		SourceVector poseToBone0 = new SourceVector();
		SourceVector poseToBone1 = new SourceVector();
		SourceVector poseToBone2 = new SourceVector();
		SourceVector poseToBone3 = new SourceVector();
		SourceVector eyeballPosition = new SourceVector();
		checked
		{
			SourceMdlBodyPart37 aBodyPart = theMdlFileData.theBodyParts[0];
			if (aBodyPart.theModels == null || aBodyPart.theModels.Count <= 0)
			{
				return;
			}
			SourceMdlModel37 aModel = aBodyPart.theModels[0];
			if (aModel.theEyeballs == null || aModel.theEyeballs.Count <= 0)
			{
				return;
			}
			line = "";
			theOutputFileStreamWriter.WriteLine(line);
			int num = aModel.theEyeballs.Count - 1;
			for (int eyeballIndex = 0; eyeballIndex <= num; eyeballIndex++)
			{
				SourceMdlEyeball37 anEyeball = aModel.theEyeballs[eyeballIndex];
				SourceMdlBone37 aBone = theMdlFileData.theBones[anEyeball.boneIndex];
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
				string eyeballTextureName = ((anEyeball.theTextureIndex != -1) ? theMdlFileData.theTextures[anEyeball.theTextureIndex].theFileName : "[unknown_texture]");
				string irisTextureName = ((anEyeball.irisMaterial != -1) ? theMdlFileData.theTextures[anEyeball.irisMaterial].theFileName : "[unknown_texture]");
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
				line += " \"";
				line += irisTextureName;
				line += "\" ";
				line += Math.Round(irisScale, 6).ToString("0.######", StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
				theMdlFileData.theFlexDescs[anEyeball.upperLidFlexDesc].theDescIsUsedByEyelid = true;
				theMdlFileData.theFlexDescs[anEyeball.lowerLidFlexDesc].theDescIsUsedByEyelid = true;
			}
		}
	}

	private void WriteEyelidLines(SourceMdlBodyPart37 aBodyPart, List<string> eyeballNames)
	{
		string line = "";
		checked
		{
			int bodyPartIndex = theMdlFileData.theBodyParts.IndexOf(aBodyPart);
			if (aBodyPart.theModels == null || aBodyPart.theModels.Count <= 0)
			{
				return;
			}
			SourceMdlModel37 aModel = aBodyPart.theModels[0];
			if (aModel.theEyeballs == null || aModel.theEyeballs.Count <= 0)
			{
				return;
			}
			line = "";
			theOutputFileStreamWriter.WriteLine(line);
			int num = aModel.theEyeballs.Count - 1;
			for (int eyeballIndex = 0; eyeballIndex <= num; eyeballIndex++)
			{
				SourceMdlEyeball37 anEyeball = aModel.theEyeballs[eyeballIndex];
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
					FlexFrame37 aFlexFrame = aBodyPart.theFlexFrames[flexFrameIndex];
					if (Operators.CompareString(aFlexFrame.flexName, eyelidName, TextCompare: false) == 0 && aFlexFrame.flexes[0].target0 == -11.0)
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
					FlexFrame37 aFlexFrame = aBodyPart.theFlexFrames[i];
					if (Operators.CompareString(aFlexFrame.flexName, eyelidName, TextCompare: false) == 0 && aFlexFrame.flexes[0].target3 == 11.0)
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
					FlexFrame37 aFlexFrame = aBodyPart.theFlexFrames[j];
					if (Operators.CompareString(aFlexFrame.flexName, eyelidName, TextCompare: false) == 0 && aFlexFrame.flexes[0].target0 == -11.0)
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
					FlexFrame37 aFlexFrame = aBodyPart.theFlexFrames[k];
					if (Operators.CompareString(aFlexFrame.flexName, eyelidName, TextCompare: false) == 0 && aFlexFrame.flexes[0].target3 == 11.0)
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
				FlexFrame37 aFlexFrame = theBodyPartForFlexWriting.theFlexFrames[frameIndex];
				line = "\t";
				line += "\t";
				if (theMdlFileData.theFlexDescs[aFlexFrame.flexes[0].flexDescIndex].theDescIsUsedByEyelid)
				{
					line += "// Already in eyelid lines: ";
				}
				line += "flex \"";
				line += aFlexFrame.flexName;
				line += "\"";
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
		line = "";
		theOutputFileStreamWriter.WriteLine(line);
		checked
		{
			int num = theMdlFileData.theFlexControllers.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlFlexController aFlexController = theMdlFileData.theFlexControllers[i];
				if (Operators.CompareString(aFlexController.theType, "eyes", TextCompare: false) != 0 || (Operators.CompareString(aFlexController.theName, "eyes_updown", TextCompare: false) != 0 && Operators.CompareString(aFlexController.theName, "eyes_rightleft", TextCompare: false) != 0) || theBodyPartForFlexWriting.theEyeballOptionIsUsed)
				{
					line = "\t";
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

	private string GetFlexRule(SourceMdlFlexRule aFlexRule)
	{
		string flexRuleEquation = "\t";
		flexRuleEquation += "%";
		flexRuleEquation += theMdlFileData.theFlexDescs[aFlexRule.flexIndex].theName;
		flexRuleEquation += " = ";
		checked
		{
			if (aFlexRule.theFlexOps != null && aFlexRule.theFlexOps.Count > 0)
			{
				Stack<IntermediateExpression> stack = new Stack<IntermediateExpression>();
				int num = aFlexRule.theFlexOps.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					SourceMdlFlexOp aFlexOp = aFlexRule.theFlexOps[i];
					if (aFlexOp.op == 1)
					{
						stack.Push(new IntermediateExpression(Math.Round(aFlexOp.value, 6).ToString("0.######", StudioDefaults.InternalNumberFormat), 10));
						continue;
					}
					if (aFlexOp.op == 2)
					{
						stack.Push(new IntermediateExpression(theMdlFileData.theFlexControllers[aFlexOp.index].theName, 10));
						continue;
					}
					if (aFlexOp.op == 3)
					{
						stack.Push(new IntermediateExpression("%" + theMdlFileData.theFlexDescs[aFlexOp.index].theName, 10));
						continue;
					}
					if (aFlexOp.op == 4)
					{
						IntermediateExpression rightIntermediate = stack.Pop();
						IntermediateExpression leftIntermediate = stack.Pop();
						string newExpr = Convert.ToString(leftIntermediate.theExpression) + " + " + Convert.ToString(rightIntermediate.theExpression);
						stack.Push(new IntermediateExpression(newExpr, 1));
						continue;
					}
					if (aFlexOp.op == 5)
					{
						IntermediateExpression rightIntermediate2 = stack.Pop();
						IntermediateExpression leftIntermediate2 = stack.Pop();
						string newExpr2 = Convert.ToString(leftIntermediate2.theExpression) + " - " + Convert.ToString(rightIntermediate2.theExpression);
						stack.Push(new IntermediateExpression(newExpr2, 1));
						continue;
					}
					if (aFlexOp.op == 6)
					{
						IntermediateExpression rightIntermediate3 = stack.Pop();
						string rightExpr = ((rightIntermediate3.thePrecedence >= 2) ? rightIntermediate3.theExpression : ("(" + Convert.ToString(rightIntermediate3.theExpression) + ")"));
						IntermediateExpression leftIntermediate3 = stack.Pop();
						string leftExpr = ((leftIntermediate3.thePrecedence >= 2) ? leftIntermediate3.theExpression : ("(" + Convert.ToString(leftIntermediate3.theExpression) + ")"));
						string newExpr3 = leftExpr + " * " + rightExpr;
						stack.Push(new IntermediateExpression(newExpr3, 2));
						continue;
					}
					if (aFlexOp.op == 7)
					{
						IntermediateExpression rightIntermediate4 = stack.Pop();
						string rightExpr = ((rightIntermediate4.thePrecedence >= 2) ? rightIntermediate4.theExpression : ("(" + Convert.ToString(rightIntermediate4.theExpression) + ")"));
						IntermediateExpression leftIntermediate4 = stack.Pop();
						string leftExpr = ((leftIntermediate4.thePrecedence >= 2) ? leftIntermediate4.theExpression : ("(" + Convert.ToString(leftIntermediate4.theExpression) + ")"));
						string newExpr4 = leftExpr + " / " + rightExpr;
						stack.Push(new IntermediateExpression(newExpr4, 2));
						continue;
					}
					if (aFlexOp.op == 8)
					{
						IntermediateExpression rightIntermediate5 = stack.Pop();
						string newExpr5 = "-" + rightIntermediate5.theExpression;
						stack.Push(new IntermediateExpression(newExpr5, 10));
						continue;
					}
					if (aFlexOp.op == 9)
					{
						continue;
					}
					if (aFlexOp.op == 10)
					{
						continue;
					}
					if (aFlexOp.op == 11)
					{
						continue;
					}
					if (aFlexOp.op == 12)
					{
						continue;
					}
					if (aFlexOp.op == 13)
					{
						IntermediateExpression rightIntermediate6 = stack.Pop();
						string rightExpr = ((rightIntermediate6.thePrecedence >= 5) ? rightIntermediate6.theExpression : ("(" + Convert.ToString(rightIntermediate6.theExpression) + ")"));
						IntermediateExpression leftIntermediate5 = stack.Pop();
						string leftExpr = ((leftIntermediate5.thePrecedence >= 5) ? leftIntermediate5.theExpression : ("(" + Convert.ToString(leftIntermediate5.theExpression) + ")"));
						string newExpr6 = " max(" + leftExpr + ", " + rightExpr + ")";
						stack.Push(new IntermediateExpression(newExpr6, 5));
						continue;
					}
					if (aFlexOp.op == 14)
					{
						IntermediateExpression rightIntermediate7 = stack.Pop();
						string rightExpr = ((rightIntermediate7.thePrecedence >= 5) ? rightIntermediate7.theExpression : ("(" + Convert.ToString(rightIntermediate7.theExpression) + ")"));
						IntermediateExpression leftIntermediate6 = stack.Pop();
						string leftExpr = ((leftIntermediate6.thePrecedence >= 5) ? leftIntermediate6.theExpression : ("(" + Convert.ToString(leftIntermediate6.theExpression) + ")"));
						string newExpr7 = " min(" + leftExpr + ", " + rightExpr + ")";
						stack.Push(new IntermediateExpression(newExpr7, 5));
						continue;
					}
					if (aFlexOp.op == 18)
					{
						int count = aFlexOp.index;
						string newExpression = "";
						IntermediateExpression intermediateExp = stack.Pop();
						newExpression += intermediateExp.theExpression;
						int num2 = count;
						for (int j = 2; j <= num2; j++)
						{
							intermediateExp = stack.Pop();
							newExpression = newExpression + " * " + intermediateExp.theExpression;
						}
						newExpression = "(" + newExpression + ")";
						stack.Push(new IntermediateExpression(newExpression, 5));
						continue;
					}
					if (aFlexOp.op == 19)
					{
						int count2 = aFlexOp.index;
						string newExpression2 = "";
						IntermediateExpression intermediateExp2 = stack.Pop();
						newExpression2 += intermediateExp2.theExpression;
						int num3 = count2;
						for (int k = 2; k <= num3; k++)
						{
							intermediateExp2 = stack.Pop();
							newExpression2 = newExpression2 + " * " + intermediateExp2.theExpression;
						}
						intermediateExp2 = stack.Pop();
						newExpression2 = intermediateExp2.theExpression + " * (1 - " + newExpression2 + ")";
						newExpression2 = "(" + newExpression2 + ")";
						stack.Push(new IntermediateExpression(newExpression2, 5));
						continue;
					}
					stack.Clear();
					break;
				}
				if (stack.Count == 1)
				{
					flexRuleEquation += stack.Peek().theExpression;
				}
				else
				{
					flexRuleEquation = ((stack.Count != 0 && stack.Count <= 1) ? "// [Empty flex rule found and ignored.]" : "// [Decompiler failed to parse expression. Please report the error with the following info: this qc file, the mdl filename that was decompiled, and where the mdl file was found (e.g. the game's name or a web link).]");
				}
			}
			return flexRuleEquation;
		}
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
		SortedList<double, List<LodQcInfo>> aLodList = new SortedList<double, List<LodQcInfo>>();
		checked
		{
			int num = theVtxFileData.theVtxBodyParts.Count - 1;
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
					SourceMdlModel37 aBodyModel = theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex];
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
		if ((theMdlFileData.flags & 0x10000) > 0)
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
					SourceMdlTexture37 aTexture = theMdlFileData.theTextures[aSkinFamily[j]];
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
					SourceMdlTexture37 aTexture = theMdlFileData.theTextures[j];
					line = "// \"";
					line += aTexture.theFileName;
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
			for (int i = 0; i <= num; i++)
			{
				SourceMdlAttachment37 anAttachment = theMdlFileData.theAttachments[i];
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

	public void WriteIncludeModelCommands()
	{
		string line = "";
		if (theMdlFileData.theIncludeModelFileNames == null)
		{
			return;
		}
		line = "";
		theOutputFileStreamWriter.WriteLine(line);
		checked
		{
			int num = theMdlFileData.theIncludeModelFileNames.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				string anIncludeModelFileName = theMdlFileData.theIncludeModelFileNames[i];
				if (!string.IsNullOrEmpty(anIncludeModelFileName))
				{
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$includemodel " : "$IncludeModel ");
					line += "\"";
					line = ((!anIncludeModelFileName.StartsWith("models/")) ? (line + anIncludeModelFileName) : (line + anIncludeModelFileName.Substring(7)));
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
				SourceMdlBone37 aBone = theMdlFileData.theBones[i];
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
				SourceMdlBone37 aBone = theMdlFileData.theBones[i];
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

	public void WriteGroupAnimation()
	{
		WritePoseParameterCommand();
		WriteIkChainCommand();
		WriteIkAutoPlayLockCommand();
		FillInWeightLists();
		WriteWeightListCommand();
		{
			WriteAnimationOrDeclareAnimationCommand();
		}
		{
			WriteSequenceOrDeclareSequenceCommand();
		}
		WriteIncludeModelCommands();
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
				SourceMdlSequenceDesc37 aSeqDesc = theMdlFileData.theSequenceDescs[i];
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
				SourceMdlAnimationDesc37 anAnimationDesc = theMdlFileData.theAnimationDescs[i];
				if (Operators.CompareString(Conversions.ToString(anAnimationDesc.theName[0]), "@", TextCompare: false) != 0)
				{
					WriteAnimationLine(anAnimationDesc);
				}
			}
		}
	}

	private void WriteAnimationLine(SourceMdlAnimationDesc37 anAnimationDesc)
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
		line += " \"";
		if (!anAnimationDesc.theName.StartsWith("a_"))
		{
			line += "a_";
		}
		anAnimationDesc.theSmdRelativePathFileName = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(anAnimationDesc.theSmdRelativePathFileName, theModelName, anAnimationDesc.theName);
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
					SourceMdlSequenceDesc37 aSequenceDesc = theMdlFileData.theSequenceDescs[i];
					WriteSequenceLine(aSequenceDesc);
				}
			}
		}
	}

	private void WriteSequenceLine(SourceMdlSequenceDesc37 aSequenceDesc)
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

	private void WriteSequenceOptions(SourceMdlSequenceDesc37 aSequenceDesc)
	{
		string line = "";
		SourceMdlAnimationDesc37 impliedAnimDesc = null;
		checked
		{
			int num = aSequenceDesc.theAnimDescIndexes.Count - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceMdlAnimationDesc37 anAnimationDesc = theMdlFileData.theAnimationDescs[aSequenceDesc.theAnimDescIndexes[j]];
				string name = anAnimationDesc.theName;
				line = "\t";
				line += "\"";
				if (Operators.CompareString(Conversions.ToString(name[0]), "@", TextCompare: false) == 0)
				{
					impliedAnimDesc = anAnimationDesc;
					anAnimationDesc.theSmdRelativePathFileName = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(anAnimationDesc.theSmdRelativePathFileName, theModelName, anAnimationDesc.theName);
					line += anAnimationDesc.theSmdRelativePathFileName;
				}
				else
				{
					if (!name.StartsWith("a_"))
					{
						line += "a_";
					}
					line += name;
				}
				line += "\"";
				theOutputFileStreamWriter.WriteLine(line);
			}
			if (Operators.CompareString(aSequenceDesc.theActivityName, "", TextCompare: false) != 0)
			{
				line = "\t";
				line += "activity ";
				line += "\"";
				line += aSequenceDesc.theActivityName;
				line += "\" ";
				line += aSequenceDesc.activityWeight.ToString(StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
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
					line += aSequenceDesc.theEvents[i].eventIndex.ToString(StudioDefaults.InternalNumberFormat);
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
					SourceMdlIkLock37 ikLock = aSequenceDesc.theIkLocks[ikLockIndex];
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
			WriteKeyValues(aSequenceDesc.theKeyValues, "keyvalues");
			WriteSequenceLayerInfo(aSequenceDesc);
			WriteSequenceNodeInfo(aSequenceDesc);
			if ((aSequenceDesc.flags & 2) > 0)
			{
				line = "\t";
				line += "snap";
				theOutputFileStreamWriter.WriteLine(line);
			}
			if ((aSequenceDesc.flags & 0x4000) > 0)
			{
				line = "\t";
				line += "worldspace";
				theOutputFileStreamWriter.WriteLine(line);
			}
			SourceMdlAnimationDesc37 firstAnimDesc = theMdlFileData.theAnimationDescs[aSequenceDesc.theAnimDescIndexes[0]];
			if (impliedAnimDesc != null)
			{
				WriteAnimationOptions(aSequenceDesc, firstAnimDesc, impliedAnimDesc);
			}
		}
	}

	private void WriteAnimationOptions(SourceMdlSequenceDesc37 aSequenceDesc, SourceMdlAnimationDesc37 anAnimationDesc, SourceMdlAnimationDesc37 impliedAnimDesc)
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
		WriteCmdListOptions(aSequenceDesc, anAnimationDesc, impliedAnimDesc);
	}

	private void WriteCmdListOptions(SourceMdlSequenceDesc37 aSequenceDesc, SourceMdlAnimationDesc37 anAnimationDesc, SourceMdlAnimationDesc37 impliedAnimDesc)
	{
		string line = "";
		if (anAnimationDesc.theIkRules != null)
		{
			int endFrameIndex = checked(anAnimationDesc.frameCount - 1);
			foreach (SourceMdlIkRule37 anIkRule in anAnimationDesc.theIkRules)
			{
				line = "\t";
				line += "ikrule";
				line += " \"";
				line += theMdlFileData.theIkChains[anIkRule.chain].theName;
				line += "\"";
				if (anIkRule.type == 1)
				{
					line += " touch \"";
					if (anIkRule.bone >= 0)
					{
						line += theMdlFileData.theBones[anIkRule.bone].theName;
					}
					line += "\"";
				}
				else if (anIkRule.type == 2)
				{
					line += " world ";
					line += anIkRule.slot.ToString(StudioDefaults.InternalNumberFormat);
				}
				else if (anIkRule.type == 3)
				{
					line += " footstep ";
					line += anIkRule.slot.ToString(StudioDefaults.InternalNumberFormat);
				}
				else if (anIkRule.type == 4)
				{
					line += " release";
				}
				double tempValue = anIkRule.contact * (double)endFrameIndex;
				line += " contact ";
				line += tempValue.ToString("0.##", StudioDefaults.InternalNumberFormat);
				line += " pad ";
				line += anIkRule.radius.ToString("0.##", StudioDefaults.InternalNumberFormat);
				line += " floor ";
				line += anIkRule.floor.ToString("0.##", StudioDefaults.InternalNumberFormat);
				line += " range ";
				line += (anIkRule.influenceStart * (double)endFrameIndex).ToString("0.##", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += (anIkRule.influencePeak * (double)endFrameIndex).ToString("0.##", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += (anIkRule.influenceTail * (double)endFrameIndex).ToString("0.##", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += (anIkRule.influenceEnd * (double)endFrameIndex).ToString("0.##", StudioDefaults.InternalNumberFormat);
				line += " height ";
				line += anIkRule.height.ToString("0.##", StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
		if ((anAnimationDesc.flags & 0x20) > 0)
		{
			line = "\t";
			line += "noanimation";
			theOutputFileStreamWriter.WriteLine(line);
		}
		if (aSequenceDesc == null && anAnimationDesc.theMovements != null)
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
		SourceMdlSequenceDesc37 aSeqDesc = null;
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

	private void WriteSequenceWeightListLine(SourceMdlSequenceDesc37 aSeqDesc)
	{
		string line = "";
		line = "\t";
		line += "weightlist ";
		line += "\"";
		line += theMdlFileData.theWeightLists[aSeqDesc.theWeightListIndex].theName;
		line += "\"";
		theOutputFileStreamWriter.WriteLine(line);
	}

	private void WriteSequenceBlendInfo(SourceMdlSequenceDesc37 aSeqDesc)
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

	private void WriteSequenceDeltaInfo(SourceMdlSequenceDesc37 aSeqDesc)
	{
		string line = "";
		if ((aSeqDesc.flags & 4) > 0)
		{
			if ((aSeqDesc.flags & 0x10) > 0)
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
		}
	}

	private void WriteSequenceLayerInfo(SourceMdlSequenceDesc37 aSeqDesc)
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
				SourceMdlAutoLayer37 layer = aSeqDesc.theAutoLayers[j];
				string otherSequenceName = theMdlFileData.theSequenceDescs[layer.sequenceIndex].theName;
				if (layer.flags == 0)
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
				line += " ";
				line += layer.influenceStart.ToString("0.##", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += layer.influencePeak.ToString("0.##", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += layer.influenceTail.ToString("0.##", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += layer.influenceEnd.ToString("0.##", StudioDefaults.InternalNumberFormat);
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
				if ((layer.flags & 0x1000) > 0)
				{
					line += " local";
				}
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
	}

	private void WriteSequenceNodeInfo(SourceMdlSequenceDesc37 aSeqDesc)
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
					double offsetX = Math.Round(theMdlFileData.theIkChains[i].theLinks[0].contact.x, 3);
					double offsetY = Math.Round(theMdlFileData.theIkChains[i].theLinks[0].contact.y, 3);
					double offsetZ = Math.Round(theMdlFileData.theIkChains[i].theLinks[0].contact.z, 3);
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$ikchain \"" : "$IKChain \"");
					line += theMdlFileData.theIkChains[i].theName;
					line += "\" \"";
					line += theMdlFileData.theBones[boneIndex].theName;
					line += "\"";
					line += " knee ";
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
					SourceMdlIkLock37 ikLock = theMdlFileData.theIkLocks[i];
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
		WriteProceduralBonesCommand();
	}

	private void WriteDefineBoneCommand()
	{
		if (!StudioDefaults.DecompileQcIncludeDefineBoneLinesIsChecked)
		{
			return;
		}
		string line = "";
		if (theMdlFileData.theBones == null)
		{
			return;
		}
		SourceVector aFixupPosition = new SourceVector();
		SourceVector aFixupRotation = new SourceVector();
		if (theMdlFileData.theBones.Count > 0)
		{
			theOutputFileStreamWriter.WriteLine();
		}
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlBone37 aBone = theMdlFileData.theBones[i];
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
				if (theMdlFileData.version == 2531)
				{
					line += " 0.000000 0.000000 0.000000";
				}
				else
				{
					line += " ";
					line += MathModule.RadiansToDegrees(aBone.rotation.y).ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += MathModule.RadiansToDegrees(aBone.rotation.z).ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += MathModule.RadiansToDegrees(aBone.rotation.x).ToString("0.######", StudioDefaults.InternalNumberFormat);
				}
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
				SourceMdlBone37 aBone = theMdlFileData.theBones[i];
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
				SourceMdlHitboxSet37 aHitboxSet = theMdlFileData.theHitboxSets[i];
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

	private void WriteHBoxCommands(List<SourceMdlHitbox37> theHitboxes, string commentTag, string hitboxSetName, ref bool theSkipBoneInBBoxCommandWasUsed)
	{
		string line = "";
		checked
		{
			int num = theHitboxes.Count - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceMdlHitbox37 aHitbox = theHitboxes[j];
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
				line += " ";
				line += "\"";
				line += aHitbox.theName;
				line += "\"";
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
				SourceMdlBodyPart37 aBodyPart = theMdlFileData.theBodyParts[bodyPartIndex];
				if (aBodyPart.theModelCommandIsUsed)
				{
					WriteModelCommand(aBodyPart);
					continue;
				}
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
						SourceMdlModel37 aBodyModel = aBodyPart.theModels[modelIndex];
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
					SourceMdlBoneController37 boneController = theMdlFileData.theBoneControllers[i];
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
				SourceMdlBone37 aBone = theMdlFileData.theBones[i];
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

	public void WriteKeyValues(string keyValuesText, string commandOrOptionText)
	{
		string line = "";
		string startText = "mdlkeyvalue\n";
		{
			if (keyValuesText != null && keyValuesText.Length > 0)
			{
				line = "";
				theOutputFileStreamWriter.WriteLine(line);
				line = commandOrOptionText;
				theOutputFileStreamWriter.WriteLine(line);
				string text = ((!keyValuesText.StartsWith(startText)) ? keyValuesText : keyValuesText.Remove(0, startText.Length));
				WriteTextLines(text, 0);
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
}

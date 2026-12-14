#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

[StandardModule]
internal sealed class Common
{
	public static string ReadPhyCollisionTextSection(BinaryReader theInputFileReader, long endOffset)
	{
		string result = "";
		{
			if (endOffset > theInputFileReader.BaseStream.Position)
			{
				result = FileManager.ReadText(theInputFileReader, checked((int)(endOffset - theInputFileReader.BaseStream.Position - 1)));
				theInputFileReader.ReadChar();
				result = result.Substring(0, result.IndexOf('\0'));
			}
		}
		return result;
	}

	public static string GetFlexRule(List<SourceMdlFlexDesc> flexDescs, List<SourceMdlFlexController> flexControllers, SourceMdlFlexRule flexRule)
	{
		string flexRuleEquation = "\t";
		flexRuleEquation += "%";
		flexRuleEquation += flexDescs[flexRule.flexIndex].theName;
		flexRuleEquation += " = ";
		checked
		{
			if (flexRule.theFlexOps != null && flexRule.theFlexOps.Count > 0)
			{
				Stack<IntermediateExpression> stack = new Stack<IntermediateExpression>();
				bool dmxFlexOpWasUsed = false;
				int num = flexRule.theFlexOps.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					SourceMdlFlexOp aFlexOp = flexRule.theFlexOps[i];
					if (aFlexOp.op == 1)
					{
						stack.Push(new IntermediateExpression(Math.Round(aFlexOp.value, 6).ToString("0.######", StudioDefaults.InternalNumberFormat), 10));
					}
					else if (aFlexOp.op == 2)
					{
						stack.Push(new IntermediateExpression(flexControllers[aFlexOp.index].theName, 10));
					}
					else if (aFlexOp.op == 3)
					{
						stack.Push(new IntermediateExpression("%" + flexDescs[aFlexOp.index].theName, 10));
					}
					else if (aFlexOp.op == 4)
					{
						IntermediateExpression rightIntermediate = stack.Pop();
						IntermediateExpression leftIntermediate = stack.Pop();
						string newExpr = Convert.ToString(leftIntermediate.theExpression) + " + " + Convert.ToString(rightIntermediate.theExpression);
						stack.Push(new IntermediateExpression(newExpr, 1));
					}
					else if (aFlexOp.op == 5)
					{
						if (stack.Count >= 2)
						{
							IntermediateExpression rightIntermediate2 = stack.Pop();
							IntermediateExpression leftIntermediate2 = stack.Pop();
							string newExpr2 = Convert.ToString(leftIntermediate2.theExpression) + " - " + Convert.ToString(rightIntermediate2.theExpression);
							stack.Push(new IntermediateExpression(newExpr2, 1));
						}
						else
						{
							IntermediateExpression rightIntermediate3 = stack.Pop();
							string newExpr3 = "-(" + rightIntermediate3.theExpression + ")";
							stack.Push(new IntermediateExpression(newExpr3, 10));
						}
					}
					else if (aFlexOp.op == 6)
					{
						IntermediateExpression rightIntermediate4 = stack.Pop();
						string rightExpr = ((rightIntermediate4.thePrecedence >= 2) ? rightIntermediate4.theExpression : ("(" + Convert.ToString(rightIntermediate4.theExpression) + ")"));
						IntermediateExpression leftIntermediate3 = stack.Pop();
						string leftExpr = ((leftIntermediate3.thePrecedence >= 2) ? leftIntermediate3.theExpression : ("(" + Convert.ToString(leftIntermediate3.theExpression) + ")"));
						string newExpr4 = leftExpr + " * " + rightExpr;
						stack.Push(new IntermediateExpression(newExpr4, 2));
					}
					else if (aFlexOp.op == 7)
					{
						IntermediateExpression rightIntermediate5 = stack.Pop();
						string rightExpr = ((rightIntermediate5.thePrecedence >= 2) ? rightIntermediate5.theExpression : ("(" + Convert.ToString(rightIntermediate5.theExpression) + ")"));
						IntermediateExpression leftIntermediate4 = stack.Pop();
						string leftExpr = ((leftIntermediate4.thePrecedence >= 2) ? leftIntermediate4.theExpression : ("(" + Convert.ToString(leftIntermediate4.theExpression) + ")"));
						string newExpr5 = leftExpr + " / " + rightExpr;
						stack.Push(new IntermediateExpression(newExpr5, 2));
					}
					else if (aFlexOp.op == 8)
					{
						IntermediateExpression rightIntermediate6 = stack.Pop();
						string newExpr6 = "-(" + rightIntermediate6.theExpression + ")";
						stack.Push(new IntermediateExpression(newExpr6, 10));
					}
					else if (aFlexOp.op == 9)
					{
					}
					else if (aFlexOp.op == 10)
					{
					}
					else if (aFlexOp.op == 11)
					{
					}
					else if (aFlexOp.op == 12)
					{
					}
					else if (aFlexOp.op == 13)
					{
						IntermediateExpression rightIntermediate7 = stack.Pop();
						string rightExpr = ((rightIntermediate7.thePrecedence >= 5) ? rightIntermediate7.theExpression : ("(" + Convert.ToString(rightIntermediate7.theExpression) + ")"));
						IntermediateExpression leftIntermediate5 = stack.Pop();
						string leftExpr = ((leftIntermediate5.thePrecedence >= 5) ? leftIntermediate5.theExpression : ("(" + Convert.ToString(leftIntermediate5.theExpression) + ")"));
						string newExpr7 = "max(" + leftExpr + ", " + rightExpr + ")";
						stack.Push(new IntermediateExpression(newExpr7, 5));
					}
					else if (aFlexOp.op == 14)
					{
						IntermediateExpression rightIntermediate8 = stack.Pop();
						string rightExpr = ((rightIntermediate8.thePrecedence >= 5) ? rightIntermediate8.theExpression : ("(" + Convert.ToString(rightIntermediate8.theExpression) + ")"));
						IntermediateExpression leftIntermediate6 = stack.Pop();
						string leftExpr = ((leftIntermediate6.thePrecedence >= 5) ? leftIntermediate6.theExpression : ("(" + Convert.ToString(leftIntermediate6.theExpression) + ")"));
						string newExpr8 = "min(" + leftExpr + ", " + rightExpr + ")";
						stack.Push(new IntermediateExpression(newExpr8, 5));
					}
					else if (aFlexOp.op == 15)
					{
						string newExpression = "(1 - (min(max(" + flexControllers[aFlexOp.index].theName + " + 1, 0), 1)))";
						stack.Push(new IntermediateExpression(newExpression, 5));
						dmxFlexOpWasUsed = true;
					}
					else if (aFlexOp.op == 16)
					{
						string newExpression2 = "(min(max(" + flexControllers[aFlexOp.index].theName + ", 0), 1))";
						stack.Push(new IntermediateExpression(newExpression2, 5));
						dmxFlexOpWasUsed = true;
					}
					else if (aFlexOp.op == 17)
					{
						SourceMdlFlexController v = flexControllers[aFlexOp.index];
						IntermediateExpression valueControllerIndex = stack.Pop();
						string flValue = flexControllers[Conversions.ToInteger(valueControllerIndex.theExpression)].theName;
						IntermediateExpression filterRampW = stack.Pop();
						IntermediateExpression filterRampZ = stack.Pop();
						IntermediateExpression filterRampY = stack.Pop();
						IntermediateExpression filterRampX = stack.Pop();
						string greaterThanX = "min(1, (-min(0, (" + filterRampX.theExpression + " - " + flValue + "))))";
						string lessThanY = "min(1, (-min(0, (" + flValue + " - " + filterRampY.theExpression + "))))";
						string remapX = "min(max((" + flValue + " - " + filterRampX.theExpression + ") / (" + filterRampY.theExpression + " - " + filterRampX.theExpression + "), 0), 1)";
						string greaterThanEqualY = "-(min(1, (-min(0, (" + flValue + " - " + filterRampY.theExpression + ")))) - 1)";
						string lessThanEqualZ = "-(min(1, (-min(0, (" + filterRampZ.theExpression + " - " + flValue + ")))) - 1)";
						string greaterThanZ = "min(1, (-min(0, (" + filterRampZ.theExpression + " - " + flValue + "))))";
						string lessThanW = "min(1, (-min(0, (" + flValue + " - " + filterRampW.theExpression + "))))";
						string remapZ = "(1 - (min(max((" + flValue + " - " + filterRampZ.theExpression + ") / (" + filterRampW.theExpression + " - " + filterRampZ.theExpression + "), 0), 1)))";
						flValue = "((" + greaterThanX + " * " + lessThanY + ") * " + remapX + ") + (" + greaterThanEqualY + " * " + lessThanEqualZ + ") + ((" + greaterThanZ + " * " + lessThanW + ") * " + remapZ + ")";
						string newExpression3 = "((" + flValue + ") * (" + v.theName + "))";
						stack.Push(new IntermediateExpression(newExpression3, 5));
						dmxFlexOpWasUsed = true;
					}
					else if (aFlexOp.op == 18)
					{
						int count = aFlexOp.index;
						string newExpression4 = "";
						IntermediateExpression intermediateExp = stack.Pop();
						newExpression4 += intermediateExp.theExpression;
						int num2 = count;
						for (int j = 2; j <= num2; j++)
						{
							intermediateExp = stack.Pop();
							newExpression4 = newExpression4 + " * " + intermediateExp.theExpression;
						}
						newExpression4 = "(" + newExpression4 + ")";
						stack.Push(new IntermediateExpression(newExpression4, 5));
						dmxFlexOpWasUsed = true;
					}
					else if (aFlexOp.op == 19)
					{
						int count2 = aFlexOp.index;
						string newExpression5 = "";
						IntermediateExpression intermediateExp2 = stack.Pop();
						newExpression5 += intermediateExp2.theExpression;
						int num3 = count2;
						for (int k = 2; k <= num3; k++)
						{
							intermediateExp2 = stack.Pop();
							newExpression5 = newExpression5 + " * " + intermediateExp2.theExpression;
						}
						intermediateExp2 = stack.Pop();
						newExpression5 = intermediateExp2.theExpression + " * (1 - " + newExpression5 + ")";
						newExpression5 = "(" + newExpression5 + ")";
						stack.Push(new IntermediateExpression(newExpression5, 5));
						dmxFlexOpWasUsed = true;
					}
					else if (aFlexOp.op == 20)
					{
						SourceMdlFlexController pCloseLidV = flexControllers[aFlexOp.index];
						string flCloseLidVMin = Math.Round(pCloseLidV.min, 6).ToString("0.######", StudioDefaults.InternalNumberFormat);
						string flCloseLidVMax = Math.Round(pCloseLidV.max, 6).ToString("0.######", StudioDefaults.InternalNumberFormat);
						string flCloseLidV = "(min(max((" + pCloseLidV.theName + " - " + flCloseLidVMin + ") / (" + flCloseLidVMax + " - " + flCloseLidVMin + "), 0), 1))";
						IntermediateExpression closeLidIndex = stack.Pop();
						SourceMdlFlexController pCloseLid = flexControllers[Conversions.ToInteger(closeLidIndex.theExpression)];
						string flCloseLidMin = Math.Round(pCloseLid.min, 6).ToString("0.######", StudioDefaults.InternalNumberFormat);
						string flCloseLidMax = Math.Round(pCloseLid.max, 6).ToString("0.######", StudioDefaults.InternalNumberFormat);
						string flCloseLid = "(min(max((" + pCloseLid.theName + " - " + flCloseLidMin + ") / (" + flCloseLidMax + " - " + flCloseLidMin + "), 0), 1))";
						IntermediateExpression blinkIndex = stack.Pop();
						IntermediateExpression eyeUpDownIndex = stack.Pop();
						SourceMdlFlexController pEyeUpDown = flexControllers[Conversions.ToInteger(eyeUpDownIndex.theExpression)];
						string flEyeUpDownMin = Math.Round(pEyeUpDown.min, 6).ToString("0.######", StudioDefaults.InternalNumberFormat);
						string flEyeUpDownMax = Math.Round(pEyeUpDown.max, 6).ToString("0.######", StudioDefaults.InternalNumberFormat);
						string flEyeUpDown = "(-1 + 2 * (min(max((" + pEyeUpDown.theName + " - " + flEyeUpDownMin + ") / (" + flEyeUpDownMax + " - " + flEyeUpDownMin + "), 0), 1)))";
						string newExpression6 = "(min(1, (1 - " + flEyeUpDown + ")) * (1 - " + flCloseLidV + ") * " + flCloseLid + ")";
						stack.Push(new IntermediateExpression(newExpression6, 5));
						dmxFlexOpWasUsed = true;
					}
					else
					{
						if (aFlexOp.op != 21)
						{
							stack.Clear();
							break;
						}
						SourceMdlFlexController pCloseLidV2 = flexControllers[aFlexOp.index];
						string flCloseLidVMin2 = Math.Round(pCloseLidV2.min, 6).ToString("0.######", StudioDefaults.InternalNumberFormat);
						string flCloseLidVMax2 = Math.Round(pCloseLidV2.max, 6).ToString("0.######", StudioDefaults.InternalNumberFormat);
						string flCloseLidV2 = "(min(max((" + pCloseLidV2.theName + " - " + flCloseLidVMin2 + ") / (" + flCloseLidVMax2 + " - " + flCloseLidVMin2 + "), 0), 1))";
						IntermediateExpression closeLidIndex2 = stack.Pop();
						SourceMdlFlexController pCloseLid2 = flexControllers[Conversions.ToInteger(closeLidIndex2.theExpression)];
						string flCloseLidMin2 = Math.Round(pCloseLid2.min, 6).ToString("0.######", StudioDefaults.InternalNumberFormat);
						string flCloseLidMax2 = Math.Round(pCloseLid2.max, 6).ToString("0.######", StudioDefaults.InternalNumberFormat);
						string flCloseLid2 = "(min(max((" + pCloseLid2.theName + " - " + flCloseLidMin2 + ") / (" + flCloseLidMax2 + " - " + flCloseLidMin2 + "), 0), 1))";
						IntermediateExpression blinkIndex2 = stack.Pop();
						IntermediateExpression eyeUpDownIndex2 = stack.Pop();
						SourceMdlFlexController pEyeUpDown2 = flexControllers[Conversions.ToInteger(eyeUpDownIndex2.theExpression)];
						string flEyeUpDownMin2 = Math.Round(pEyeUpDown2.min, 6).ToString("0.######", StudioDefaults.InternalNumberFormat);
						string flEyeUpDownMax2 = Math.Round(pEyeUpDown2.max, 6).ToString("0.######", StudioDefaults.InternalNumberFormat);
						string flEyeUpDown2 = "(-1 + 2 * (min(max((" + pEyeUpDown2.theName + " - " + flEyeUpDownMin2 + ") / (" + flEyeUpDownMax2 + " - " + flEyeUpDownMin2 + "), 0), 1)))";
						string newExpression7 = "(min(1, (1 + " + flEyeUpDown2 + ")) * " + flCloseLidV2 + " * " + flCloseLid2 + ")";
						stack.Push(new IntermediateExpression(newExpression7, 5));
						dmxFlexOpWasUsed = true;
					}
				}
				if (dmxFlexOpWasUsed)
				{
					flexRuleEquation = flexRuleEquation + stack.Peek().theExpression + " // WARNING: Expression is an approximation of what can only be done via DMX file.";
				}
				else if (stack.Count == 1)
				{
					flexRuleEquation += stack.Peek().theExpression;
				}
				else
				{
					flexRuleEquation = ((stack.Count != 0 && stack.Count <= 1) ? "// [Empty flex rule found and ignored.]" : ("// " + flexRuleEquation + stack.Peek().theExpression + " // ERROR: Unknown flex operation."));
				}
			}
			return flexRuleEquation;
		}
	}

	public static void ProcessTexturePaths(List<string> theTexturePaths, List<SourceMdlTexture> theTextures, List<string> theModifiedTexturePaths, List<string> theModifiedTextureFileNames)
	{
		if (theTexturePaths != null)
		{
			foreach (string aTexturePath in theTexturePaths)
			{
				theModifiedTexturePaths.Add(aTexturePath);
			}
		}
		if (theTextures != null)
		{
			foreach (SourceMdlTexture aTexture in theTextures)
			{
				theModifiedTextureFileNames.Add(aTexture.thePathFileName);
			}
		}
		if (StudioDefaults.DecompileRemovePathFromSmdMaterialFileNamesIsChecked)
		{
			SourceFileNamesModule.MovePathsFromTextureFileNamesToTexturePaths(ref theModifiedTexturePaths, ref theModifiedTextureFileNames);
		}
	}

	public static void WriteHeaderComment(StreamWriter outputFileStreamWriter)
	{
		if (!StudioDefaults.DecompileStricterFormatIsChecked)
		{
			string line = "";
			line = "// ";
			line += "Created by Pipewrench (Crowbar 0.74)";
			outputFileStreamWriter.WriteLine(line);
		}
	}
}

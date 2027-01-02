#nullable disable
using System;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceQcFile06
{
	private StreamWriter theOutputFileStreamWriter;

	private SourceMdlFileData06 theMdlFileData;

	private string theModelName;

	private string theOutputPath;

	private string theOutputFileNameWithoutExtension;

	public SourceQcFile06(StreamWriter outputFileStream, string outputPathFileName, SourceMdlFileData06 mdlFileData, string modelName)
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
				SourceMdlBodyPart06 aBodyPart = theMdlFileData.theBodyParts[bodyPartIndex];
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
						SourceMdlModel06 aBodyModel = aBodyPart.theModels[modelIndex];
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
							line += aBodyModel.theSmdFileName;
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
				for (int boneControllerIndex = 0; boneControllerIndex <= num; boneControllerIndex++)
				{
					SourceMdlBoneController06 boneController = theMdlFileData.theBoneControllers[boneControllerIndex];
					line = ((!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$controller " : "$Controller ");
					line += boneControllerIndex.ToString(StudioDefaults.InternalNumberFormat);
					line += " \"";
					line += theMdlFileData.theBones[boneController.boneIndex].theName;
					line += "\" ";
					line += SourceModule06.GetControlText(boneController.type);
					line += " ";
					line += boneController.startAngleDegrees.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += boneController.endAngleDegrees.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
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
				for (int sequenceGroupIndex = 0; sequenceGroupIndex <= num; sequenceGroupIndex++)
				{
					SourceMdlSequenceDesc06 aSequence = theMdlFileData.theSequences[sequenceGroupIndex];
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

	private void WriteSequenceOptions(SourceMdlSequenceDesc06 aSequenceDesc)
	{
		string line = "";
		checked
		{
			int num = aSequenceDesc.blendCount - 1;
			for (int blendIndex = 0; blendIndex <= num; blendIndex++)
			{
				if (aSequenceDesc.blendCount == 1)
				{
					aSequenceDesc.theSmdRelativePathFileName = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(aSequenceDesc.theSmdRelativePathFileName, theModelName, aSequenceDesc.theName, -1);
				}
				else
				{
					aSequenceDesc.theSmdRelativePathFileName = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(aSequenceDesc.theSmdRelativePathFileName, theModelName, aSequenceDesc.theName, blendIndex);
				}
				line = "\t";
				line += "\"";
				line += aSequenceDesc.theSmdRelativePathFileName;
				line += "\"";
				theOutputFileStreamWriter.WriteLine(line);
			}
			if (aSequenceDesc.theEvents != null)
			{
				int num2 = aSequenceDesc.theEvents.Count - 1;
				for (int j = 0; j <= num2; j++)
				{
					int frameIndex = ((aSequenceDesc.frameCount > 1) ? aSequenceDesc.theEvents[j].frameIndex : 0);
					line = "\t";
					line += "{ ";
					line += "event ";
					line += aSequenceDesc.theEvents[j].eventType.ToString(StudioDefaults.InternalNumberFormat);
					line += " ";
					line += frameIndex.ToString(StudioDefaults.InternalNumberFormat);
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
				line += SourceModule06.GetMultipleControlText(aSequenceDesc.motiontype);
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
	}
}

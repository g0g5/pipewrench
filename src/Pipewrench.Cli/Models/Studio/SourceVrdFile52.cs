#nullable disable
using System.IO;

namespace Pipewrench.Assets.Studio;

internal class SourceVrdFile52
{
	private StreamWriter theOutputFileStreamWriter;

	private SourceMdlFileData52 theMdlFileData;

	public SourceVrdFile52(StreamWriter outputFileStream, SourceMdlFileData52 mdlFileData)
	{
		theOutputFileStreamWriter = outputFileStream;
		theMdlFileData = mdlFileData;
	}

	public void WriteHeaderComment()
	{
		Common.WriteHeaderComment(theOutputFileStreamWriter);
	}

	public void WriteCommands()
	{
		if (theMdlFileData.theBones == null)
		{
			return;
		}
		string line = "";
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlBone52 aBone = theMdlFileData.theBones[i];
				if (aBone.proceduralRuleOffset != 0 && aBone.proceduralRuleType != 1 && aBone.proceduralRuleType == 2)
				{
					SourceMdlBone52 aParentBone = theMdlFileData.theBones[aBone.parentBoneIndex];
					SourceMdlBone52 aControlBone = theMdlFileData.theBones[aBone.theQuatInterpBone.controlBoneIndex];
					SourceMdlBone52 aParentControlBone = theMdlFileData.theBones[aControlBone.parentBoneIndex];
					string aBoneName = StringClass.RemoveUptoAndIncludingFirstDotCharacterFromString(aBone.theName);
					string aParentBoneName = StringClass.RemoveUptoAndIncludingFirstDotCharacterFromString(aParentBone.theName);
					string aParentControlBoneName = StringClass.RemoveUptoAndIncludingFirstDotCharacterFromString(aParentControlBone.theName);
					string aControlBoneName = StringClass.RemoveUptoAndIncludingFirstDotCharacterFromString(aControlBone.theName);
					theOutputFileStreamWriter.WriteLine();
					line = "<helper>";
					line += " ";
					line += aBoneName;
					line += " ";
					line += aParentBoneName;
					line += " ";
					line += aParentControlBoneName;
					line += " ";
					line += aControlBoneName;
					theOutputFileStreamWriter.WriteLine(line);
					line = "<basepos>";
					line += " ";
					line += "0";
					line += " ";
					line += "0";
					line += " ";
					line += "0";
					theOutputFileStreamWriter.WriteLine(line);
					int num2 = aBone.theQuatInterpBone.theTriggers.Count - 1;
					for (int triggerIndex = 0; triggerIndex <= num2; triggerIndex++)
					{
						SourceMdlQuatInterpBoneInfo aTrigger = aBone.theQuatInterpBone.theTriggers[triggerIndex];
						SourceVector aTriggerTrigger = MathModule.ToEulerAngles(aTrigger.trigger);
						SourceVector aTriggerQuat = MathModule.ToEulerAngles(aTrigger.quat);
						line = "<trigger>";
						line += " ";
						line += MathModule.RadiansToDegrees(1.0 / aTrigger.inverseToleranceAngle).ToString("0.######", StudioDefaults.InternalNumberFormat);
						line += " ";
						line += MathModule.RadiansToDegrees(aTriggerTrigger.x).ToString("0.######", StudioDefaults.InternalNumberFormat);
						line += " ";
						line += MathModule.RadiansToDegrees(aTriggerTrigger.y).ToString("0.######", StudioDefaults.InternalNumberFormat);
						line += " ";
						line += MathModule.RadiansToDegrees(aTriggerTrigger.z).ToString("0.######", StudioDefaults.InternalNumberFormat);
						line += " ";
						line += MathModule.RadiansToDegrees(aTriggerQuat.x).ToString("0.######", StudioDefaults.InternalNumberFormat);
						line += " ";
						line += MathModule.RadiansToDegrees(aTriggerQuat.y).ToString("0.######", StudioDefaults.InternalNumberFormat);
						line += " ";
						line += MathModule.RadiansToDegrees(aTriggerQuat.z).ToString("0.######", StudioDefaults.InternalNumberFormat);
						line += " ";
						line += aTrigger.pos.x.ToString("0.######", StudioDefaults.InternalNumberFormat);
						line += " ";
						line += aTrigger.pos.y.ToString("0.######", StudioDefaults.InternalNumberFormat);
						line += " ";
						line += aTrigger.pos.z.ToString("0.######", StudioDefaults.InternalNumberFormat);
						theOutputFileStreamWriter.WriteLine(line);
					}
				}
			}
		}
	}
}

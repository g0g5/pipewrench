#nullable disable
using System.IO;

namespace Pipewrench.Assets.Studio;

internal class SourceVrdFile49
{
	private StreamWriter theOutputFileStreamWriter;

	private SourceMdlFileData49 theMdlFileData;

	public SourceVrdFile49(StreamWriter outputFileStream, SourceMdlFileData49 mdlFileData)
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
				SourceMdlBone aBone = theMdlFileData.theBones[i];
				if (aBone.proceduralRuleOffset == 0 || aBone.proceduralRuleType == 1)
				{
					continue;
				}
				if (aBone.proceduralRuleType == 2)
				{
					SourceMdlBone aParentBone = theMdlFileData.theBones[aBone.parentBoneIndex];
					SourceMdlBone aControlBone = theMdlFileData.theBones[aBone.theQuatInterpBone.controlBoneIndex];
					SourceMdlBone aParentControlBone = theMdlFileData.theBones[aControlBone.parentBoneIndex];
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
				else if (aBone.proceduralRuleType == 3 || aBone.proceduralRuleType == 4)
				{
					string aBoneName = StringClass.RemoveUptoAndIncludingFirstDotCharacterFromString(aBone.theName);
					SourceMdlBone aParentBone = theMdlFileData.theBones[aBone.theAimAtBone.parentBoneIndex];
					string aParentBoneName = StringClass.RemoveUptoAndIncludingFirstDotCharacterFromString(aParentBone.theName);
					string anAimName;
					if (aBone.proceduralRuleType == 3)
					{
						SourceMdlBone anAimBone = theMdlFileData.theBones[aBone.theAimAtBone.aimBoneOrAttachmentIndex];
						anAimName = StringClass.RemoveUptoAndIncludingFirstDotCharacterFromString(anAimBone.theName);
					}
					else
					{
						SourceMdlAttachment anAimAttachment = theMdlFileData.theAttachments[aBone.theAimAtBone.aimBoneOrAttachmentIndex];
						anAimName = StringClass.RemoveUptoAndIncludingFirstDotCharacterFromString(anAimAttachment.theName);
					}
					line = "<aimconstraint>";
					line += " ";
					line += aBoneName;
					line += " ";
					line += aParentBoneName;
					line += " ";
					line += anAimName;
					theOutputFileStreamWriter.WriteLine(line);
					line = "<aimvector>";
					line += " ";
					line += aBone.theAimAtBone.aim.x.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aBone.theAimAtBone.aim.y.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aBone.theAimAtBone.aim.z.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "<upvector>";
					line += " ";
					line += aBone.theAimAtBone.up.x.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aBone.theAimAtBone.up.y.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aBone.theAimAtBone.up.z.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
					line = "<basepos>";
					line += " ";
					line += aBone.theAimAtBone.basePos.x.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aBone.theAimAtBone.basePos.y.ToString("0.######", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aBone.theAimAtBone.basePos.z.ToString("0.######", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}
}

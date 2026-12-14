#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlFile49
{
	protected BinaryReader theInputFileReader;

	protected SourceMdlFileData49 theMdlFileData;

	public SourceMdlFile49(BinaryReader mdlFileReader, SourceMdlFileData49 mdlFileData)
	{
		theInputFileReader = mdlFileReader;
		theMdlFileData = mdlFileData;
	}

	protected SourceMdlFile49()
	{
	}

	public void ReadMdlHeader00(string logDescription)
	{
		theMdlFileData.id = theInputFileReader.ReadChars(4);
		theMdlFileData.theID = new string(theMdlFileData.id);
		theMdlFileData.version = theInputFileReader.ReadInt32();
		theMdlFileData.checksum = theInputFileReader.ReadInt32();
		theMdlFileData.name = theInputFileReader.ReadChars(64);
		theMdlFileData.theModelName = new string(theMdlFileData.name).Trim(new char[1]);
		theMdlFileData.fileSize = theInputFileReader.ReadInt32();
		theMdlFileData.theActualFileSize = theInputFileReader.BaseStream.Length;
		if (Operators.CompareString(logDescription, "", TextCompare: false) != 0)
		{
		}
	}

	public void ReadMdlHeader01(string logDescription)
	{
		theMdlFileData.eyePosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.eyePosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.eyePosition.z = theInputFileReader.ReadSingle();
		theMdlFileData.illuminationPosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.illuminationPosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.illuminationPosition.z = theInputFileReader.ReadSingle();
		theMdlFileData.hullMinPosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.hullMinPosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.hullMinPosition.z = theInputFileReader.ReadSingle();
		theMdlFileData.hullMaxPosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.hullMaxPosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.hullMaxPosition.z = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMinPosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMinPosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMinPosition.z = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMaxPosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMaxPosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMaxPosition.z = theInputFileReader.ReadSingle();
		theMdlFileData.flags = theInputFileReader.ReadInt32();
		theMdlFileData.boneCount = theInputFileReader.ReadInt32();
		theMdlFileData.boneOffset = theInputFileReader.ReadInt32();
		theMdlFileData.boneControllerCount = theInputFileReader.ReadInt32();
		theMdlFileData.boneControllerOffset = theInputFileReader.ReadInt32();
		theMdlFileData.hitboxSetCount = theInputFileReader.ReadInt32();
		theMdlFileData.hitboxSetOffset = theInputFileReader.ReadInt32();
		if (theMdlFileData.hitboxSetCount > 64)
		{
			theMdlFileData.hitboxSetCount = 64;
		}
		theMdlFileData.localAnimationCount = theInputFileReader.ReadInt32();
		theMdlFileData.localAnimationOffset = theInputFileReader.ReadInt32();
		theMdlFileData.localSequenceCount = theInputFileReader.ReadInt32();
		theMdlFileData.localSequenceOffset = theInputFileReader.ReadInt32();
		theMdlFileData.activityListVersion = theInputFileReader.ReadInt32();
		theMdlFileData.eventsIndexed = theInputFileReader.ReadInt32();
		theMdlFileData.textureCount = theInputFileReader.ReadInt32();
		theMdlFileData.textureOffset = theInputFileReader.ReadInt32();
		theMdlFileData.texturePathCount = theInputFileReader.ReadInt32();
		theMdlFileData.texturePathOffset = theInputFileReader.ReadInt32();
		theMdlFileData.skinReferenceCount = theInputFileReader.ReadInt32();
		theMdlFileData.skinFamilyCount = theInputFileReader.ReadInt32();
		theMdlFileData.skinFamilyOffset = theInputFileReader.ReadInt32();
		theMdlFileData.bodyPartCount = theInputFileReader.ReadInt32();
		theMdlFileData.bodyPartOffset = theInputFileReader.ReadInt32();
		theMdlFileData.localAttachmentCount = theInputFileReader.ReadInt32();
		theMdlFileData.localAttachmentOffset = theInputFileReader.ReadInt32();
		theMdlFileData.localNodeCount = theInputFileReader.ReadInt32();
		theMdlFileData.localNodeOffset = theInputFileReader.ReadInt32();
		theMdlFileData.localNodeNameOffset = theInputFileReader.ReadInt32();
		if (theMdlFileData.localNodeCount > 100)
		{
			theMdlFileData.localNodeCount = 100;
		}
		theMdlFileData.flexDescCount = theInputFileReader.ReadInt32();
		theMdlFileData.flexDescOffset = theInputFileReader.ReadInt32();
		theMdlFileData.flexControllerCount = theInputFileReader.ReadInt32();
		theMdlFileData.flexControllerOffset = theInputFileReader.ReadInt32();
		theMdlFileData.flexRuleCount = theInputFileReader.ReadInt32();
		theMdlFileData.flexRuleOffset = theInputFileReader.ReadInt32();
		theMdlFileData.ikChainCount = theInputFileReader.ReadInt32();
		theMdlFileData.ikChainOffset = theInputFileReader.ReadInt32();
		theMdlFileData.mouthCount = theInputFileReader.ReadInt32();
		theMdlFileData.mouthOffset = theInputFileReader.ReadInt32();
		theMdlFileData.localPoseParamaterCount = theInputFileReader.ReadInt32();
		theMdlFileData.localPoseParameterOffset = theInputFileReader.ReadInt32();
		theMdlFileData.surfacePropOffset = theInputFileReader.ReadInt32();
		checked
		{
			if (theMdlFileData.surfacePropOffset > 0)
			{
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				theInputFileReader.BaseStream.Seek(theMdlFileData.surfacePropOffset, SeekOrigin.Begin);
				long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
				theMdlFileData.theSurfacePropName = FileManager.ReadNullTerminatedString(theInputFileReader);
				long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			else
			{
				theMdlFileData.theSurfacePropName = "";
			}
			theMdlFileData.keyValueOffset = theInputFileReader.ReadInt32();
			theMdlFileData.keyValueSize = theInputFileReader.ReadInt32();
			theMdlFileData.localIkAutoPlayLockCount = theInputFileReader.ReadInt32();
			theMdlFileData.localIkAutoPlayLockOffset = theInputFileReader.ReadInt32();
			theMdlFileData.mass = theInputFileReader.ReadSingle();
			theMdlFileData.contents = theInputFileReader.ReadInt32();
			theMdlFileData.includeModelCount = theInputFileReader.ReadInt32();
			theMdlFileData.includeModelOffset = theInputFileReader.ReadInt32();
			theMdlFileData.virtualModelP = theInputFileReader.ReadInt32();
			theMdlFileData.animBlockNameOffset = theInputFileReader.ReadInt32();
			theMdlFileData.animBlockCount = theInputFileReader.ReadInt32();
			theMdlFileData.animBlockOffset = theInputFileReader.ReadInt32();
			theMdlFileData.animBlockModelP = theInputFileReader.ReadInt32();
			if (theMdlFileData.animBlockCount > 0)
			{
				if (theMdlFileData.animBlockNameOffset > 0)
				{
					long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
					theInputFileReader.BaseStream.Seek(theMdlFileData.animBlockNameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					theMdlFileData.theAnimBlockRelativePathFileName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
					theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
				}
				if (theMdlFileData.animBlockOffset > 0)
				{
					long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
					theInputFileReader.BaseStream.Seek(theMdlFileData.animBlockOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					theMdlFileData.theAnimBlocks = new List<SourceMdlAnimBlock>();
					int num = theMdlFileData.animBlockCount - 1;
					for (int offset = 0; offset <= num; offset++)
					{
						SourceMdlAnimBlock anAnimBlock = new SourceMdlAnimBlock();
						anAnimBlock.dataStart = theInputFileReader.ReadInt32();
						anAnimBlock.dataEnd = theInputFileReader.ReadInt32();
						theMdlFileData.theAnimBlocks.Add(anAnimBlock);
					}
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
					theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
				}
			}
			theMdlFileData.boneTableByNameOffset = theInputFileReader.ReadInt32();
			theMdlFileData.vertexBaseP = theInputFileReader.ReadInt32();
			theMdlFileData.indexBaseP = theInputFileReader.ReadInt32();
			theMdlFileData.directionalLightDot = theInputFileReader.ReadByte();
			theMdlFileData.rootLod = theInputFileReader.ReadByte();
			theMdlFileData.allowedRootLodCount_VERSION48 = theInputFileReader.ReadByte();
			theMdlFileData.unused = theInputFileReader.ReadByte();
			theMdlFileData.zeroframecacheindex_VERSION44to47 = theInputFileReader.ReadInt32();
			theMdlFileData.flexControllerUiCount = theInputFileReader.ReadInt32();
			theMdlFileData.flexControllerUiOffset = theInputFileReader.ReadInt32();
			theMdlFileData.vertAnimFixedPointScale = theInputFileReader.ReadSingle();
			theMdlFileData.surfacePropLookup = theInputFileReader.ReadInt32();
			theMdlFileData.studioHeader2Offset = theInputFileReader.ReadInt32();
			theMdlFileData.unused2 = theInputFileReader.ReadInt32();
			if (theMdlFileData.bodyPartCount == 0 && theMdlFileData.localSequenceCount > 0)
			{
				theMdlFileData.theMdlFileOnlyHasAnimations = true;
			}
		}
	}

	public void ReadMdlHeader02(string logDescription)
	{
		long fileOffsetStart = theInputFileReader.BaseStream.Position;
		theMdlFileData.sourceBoneTransformCount = theInputFileReader.ReadInt32();
		theMdlFileData.sourceBoneTransformOffset = theInputFileReader.ReadInt32();
		theMdlFileData.illumPositionAttachmentNumber = theInputFileReader.ReadInt32();
		theMdlFileData.maxEyeDeflection = theInputFileReader.ReadSingle();
		theMdlFileData.linearBoneOffset = theInputFileReader.ReadInt32();
		theMdlFileData.nameCopyOffset = theInputFileReader.ReadInt32();
		checked
		{
			if (theMdlFileData.nameCopyOffset > 0)
			{
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				theInputFileReader.BaseStream.Seek(fileOffsetStart + theMdlFileData.nameCopyOffset, SeekOrigin.Begin);
				theMdlFileData.theNameCopy = FileManager.ReadNullTerminatedString(theInputFileReader);
				theMdlFileData.theModelName = theMdlFileData.theNameCopy;
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			else
			{
				theMdlFileData.theNameCopy = "";
			}
			theMdlFileData.boneFlexDriverCount = theInputFileReader.ReadInt32();
			theMdlFileData.boneFlexDriverOffset = theInputFileReader.ReadInt32();
			theMdlFileData.unknownValue = theInputFileReader.ReadInt32();
			theMdlFileData.bodygroupPresetCount = theInputFileReader.ReadInt32();
			theMdlFileData.bodygroupPresetOffset = fileOffsetStart + theInputFileReader.ReadInt32();
			int num = theMdlFileData.reserved.Length - 1;
			for (int x = 0; x <= num; x++)
			{
				theMdlFileData.reserved[x] = theInputFileReader.ReadInt32();
			}
		}
	}

	public void ReadBones()
	{
		if (theMdlFileData.boneCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.boneOffset, SeekOrigin.Begin);
			theMdlFileData.theBones = new List<SourceMdlBone>();
			int num = theMdlFileData.boneCount - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				long boneInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlBone aBone = new SourceMdlBone();
				aBone.nameOffset = theInputFileReader.ReadInt32();
				aBone.parentBoneIndex = theInputFileReader.ReadInt32();
				int num2 = aBone.boneControllerIndex.Length - 1;
				for (int j = 0; j <= num2; j++)
				{
					aBone.boneControllerIndex[j] = theInputFileReader.ReadInt32();
				}
				aBone.position = new SourceVector();
				aBone.position.x = theInputFileReader.ReadSingle();
				aBone.position.y = theInputFileReader.ReadSingle();
				aBone.position.z = theInputFileReader.ReadSingle();
				aBone.quat = new SourceQuaternion();
				aBone.quat.x = theInputFileReader.ReadSingle();
				aBone.quat.y = theInputFileReader.ReadSingle();
				aBone.quat.z = theInputFileReader.ReadSingle();
				aBone.quat.w = theInputFileReader.ReadSingle();
				aBone.rotation = new SourceVector();
				aBone.rotation.x = theInputFileReader.ReadSingle();
				aBone.rotation.y = theInputFileReader.ReadSingle();
				aBone.rotation.z = theInputFileReader.ReadSingle();
				aBone.positionScale = new SourceVector();
				aBone.positionScale.x = theInputFileReader.ReadSingle();
				aBone.positionScale.y = theInputFileReader.ReadSingle();
				aBone.positionScale.z = theInputFileReader.ReadSingle();
				aBone.rotationScale = new SourceVector();
				aBone.rotationScale.x = theInputFileReader.ReadSingle();
				aBone.rotationScale.y = theInputFileReader.ReadSingle();
				aBone.rotationScale.z = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn0 = new SourceVector();
				aBone.poseToBoneColumn1 = new SourceVector();
				aBone.poseToBoneColumn2 = new SourceVector();
				aBone.poseToBoneColumn3 = new SourceVector();
				aBone.poseToBoneColumn0.x = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn1.x = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn2.x = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn3.x = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn0.y = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn1.y = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn2.y = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn3.y = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn0.z = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn1.z = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn2.z = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn3.z = theInputFileReader.ReadSingle();
				aBone.qAlignment = new SourceQuaternion();
				aBone.qAlignment.x = theInputFileReader.ReadSingle();
				aBone.qAlignment.y = theInputFileReader.ReadSingle();
				aBone.qAlignment.z = theInputFileReader.ReadSingle();
				aBone.qAlignment.w = theInputFileReader.ReadSingle();
				aBone.flags = theInputFileReader.ReadInt32();
				aBone.proceduralRuleType = theInputFileReader.ReadInt32();
				aBone.proceduralRuleOffset = theInputFileReader.ReadInt32();
				aBone.physicsBoneIndex = theInputFileReader.ReadInt32();
				aBone.surfacePropNameOffset = theInputFileReader.ReadInt32();
				aBone.contents = theInputFileReader.ReadInt32();
				int k = 0;
				do
				{
					aBone.unused[k] = theInputFileReader.ReadInt32();
					k++;
				}
				while (k <= 7);
				theMdlFileData.theBones.Add(aBone);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aBone.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(boneInputFileStreamPosition + aBone.nameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aBone.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else if (aBone.theName == null)
				{
					aBone.theName = "";
				}
				if (!theMdlFileData.theBoneNameToBoneIndexMap.ContainsKey(aBone.theName))
				{
					theMdlFileData.theBoneNameToBoneIndexMap.Add(aBone.theName, boneIndex);
				}
				if (aBone.proceduralRuleOffset != 0)
				{
					if (aBone.proceduralRuleType == 1)
					{
						ReadAxisInterpBone(boneInputFileStreamPosition, aBone);
					}
					else if (aBone.proceduralRuleType == 2)
					{
						theMdlFileData.theProceduralBonesCommandIsUsed = true;
						ReadQuatInterpBone(boneInputFileStreamPosition, aBone);
					}
					else if (aBone.proceduralRuleType == 3 || aBone.proceduralRuleType == 4)
					{
						theMdlFileData.theProceduralBonesCommandIsUsed = true;
						ReadAimAtBone(boneInputFileStreamPosition, aBone);
					}
					else if (aBone.proceduralRuleType == 5)
					{
						ReadJiggleBone(boneInputFileStreamPosition, aBone);
					}
				}
				if (aBone.surfacePropNameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(boneInputFileStreamPosition + aBone.surfacePropNameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aBone.theSurfacePropName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aBone.theSurfacePropName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadAxisInterpBone(long boneInputFileStreamPosition, SourceMdlBone aBone)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(boneInputFileStreamPosition + aBone.proceduralRuleOffset, SeekOrigin.Begin);
			long axisInterpBoneInputFileStreamPosition = theInputFileReader.BaseStream.Position;
			aBone.theAxisInterpBone = new SourceMdlAxisInterpBone();
			aBone.theAxisInterpBone.control = theInputFileReader.ReadInt32();
			int num = aBone.theAxisInterpBone.pos.Length - 1;
			for (int x = 0; x <= num; x++)
			{
				aBone.theAxisInterpBone.pos[x].x = theInputFileReader.ReadSingle();
				aBone.theAxisInterpBone.pos[x].y = theInputFileReader.ReadSingle();
				aBone.theAxisInterpBone.pos[x].z = theInputFileReader.ReadSingle();
			}
			int num2 = aBone.theAxisInterpBone.quat.Length - 1;
			for (int i = 0; i <= num2; i++)
			{
				aBone.theAxisInterpBone.quat[i].x = theInputFileReader.ReadSingle();
				aBone.theAxisInterpBone.quat[i].y = theInputFileReader.ReadSingle();
				aBone.theAxisInterpBone.quat[i].z = theInputFileReader.ReadSingle();
				aBone.theAxisInterpBone.quat[i].z = theInputFileReader.ReadSingle();
			}
			long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
			theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
		}
	}

	private void ReadQuatInterpBone(long boneInputFileStreamPosition, SourceMdlBone aBone)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(boneInputFileStreamPosition + aBone.proceduralRuleOffset, SeekOrigin.Begin);
			long quatInterpBoneInputFileStreamPosition = theInputFileReader.BaseStream.Position;
			aBone.theQuatInterpBone = new SourceMdlQuatInterpBone();
			aBone.theQuatInterpBone.controlBoneIndex = theInputFileReader.ReadInt32();
			aBone.theQuatInterpBone.triggerCount = theInputFileReader.ReadInt32();
			aBone.theQuatInterpBone.triggerOffset = theInputFileReader.ReadInt32();
			long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
			if (aBone.theQuatInterpBone.triggerCount > 0 && aBone.theQuatInterpBone.triggerOffset != 0)
			{
				ReadTriggers(quatInterpBoneInputFileStreamPosition, aBone.theQuatInterpBone);
			}
			theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
		}
	}

	private void ReadAimAtBone(long boneInputFileStreamPosition, SourceMdlBone aBone)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(boneInputFileStreamPosition + aBone.proceduralRuleOffset, SeekOrigin.Begin);
			long aimAtBoneInputFileStreamPosition = theInputFileReader.BaseStream.Position;
			aBone.theAimAtBone = new SourceMdlAimAtBone();
			aBone.theAimAtBone.parentBoneIndex = theInputFileReader.ReadInt32();
			aBone.theAimAtBone.aimBoneOrAttachmentIndex = theInputFileReader.ReadInt32();
			aBone.theAimAtBone.aim = new SourceVector();
			aBone.theAimAtBone.aim.x = theInputFileReader.ReadSingle();
			aBone.theAimAtBone.aim.y = theInputFileReader.ReadSingle();
			aBone.theAimAtBone.aim.z = theInputFileReader.ReadSingle();
			aBone.theAimAtBone.up = new SourceVector();
			aBone.theAimAtBone.up.x = theInputFileReader.ReadSingle();
			aBone.theAimAtBone.up.y = theInputFileReader.ReadSingle();
			aBone.theAimAtBone.up.z = theInputFileReader.ReadSingle();
			aBone.theAimAtBone.basePos = new SourceVector();
			aBone.theAimAtBone.basePos.x = theInputFileReader.ReadSingle();
			aBone.theAimAtBone.basePos.y = theInputFileReader.ReadSingle();
			aBone.theAimAtBone.basePos.z = theInputFileReader.ReadSingle();
		}
	}

	private void ReadTriggers(long quatInterpBoneInputFileStreamPosition, SourceMdlQuatInterpBone aQuatInterpBone)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(quatInterpBoneInputFileStreamPosition + aQuatInterpBone.triggerOffset, SeekOrigin.Begin);
			aQuatInterpBone.theTriggers = new List<SourceMdlQuatInterpBoneInfo>();
			int num = aQuatInterpBone.triggerCount - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceMdlQuatInterpBoneInfo aTrigger = new SourceMdlQuatInterpBoneInfo();
				aTrigger.inverseToleranceAngle = theInputFileReader.ReadSingle();
				aTrigger.trigger = new SourceQuaternion();
				aTrigger.trigger.x = theInputFileReader.ReadSingle();
				aTrigger.trigger.y = theInputFileReader.ReadSingle();
				aTrigger.trigger.z = theInputFileReader.ReadSingle();
				aTrigger.trigger.w = theInputFileReader.ReadSingle();
				aTrigger.pos = new SourceVector();
				aTrigger.pos.x = theInputFileReader.ReadSingle();
				aTrigger.pos.y = theInputFileReader.ReadSingle();
				aTrigger.pos.z = theInputFileReader.ReadSingle();
				aTrigger.quat = new SourceQuaternion();
				aTrigger.quat.x = theInputFileReader.ReadSingle();
				aTrigger.quat.y = theInputFileReader.ReadSingle();
				aTrigger.quat.z = theInputFileReader.ReadSingle();
				aTrigger.quat.w = theInputFileReader.ReadSingle();
				aQuatInterpBone.theTriggers.Add(aTrigger);
			}
		}
	}

	private void ReadJiggleBone(long boneInputFileStreamPosition, SourceMdlBone aBone)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(boneInputFileStreamPosition + aBone.proceduralRuleOffset, SeekOrigin.Begin);
			aBone.theJiggleBone = new SourceMdlJiggleBone();
			aBone.theJiggleBone.flags = theInputFileReader.ReadInt32();
			aBone.theJiggleBone.length = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.tipMass = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.yawStiffness = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.yawDamping = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.pitchStiffness = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.pitchDamping = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.alongStiffness = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.alongDamping = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.angleLimit = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.minYaw = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.maxYaw = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.yawFriction = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.yawBounce = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.minPitch = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.maxPitch = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.pitchFriction = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.pitchBounce = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.baseMass = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.baseStiffness = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.baseDamping = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.baseMinLeft = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.baseMaxLeft = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.baseLeftFriction = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.baseMinUp = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.baseMaxUp = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.baseUpFriction = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.baseMinForward = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.baseMaxForward = theInputFileReader.ReadSingle();
			aBone.theJiggleBone.baseForwardFriction = theInputFileReader.ReadSingle();
			if ((aBone.theJiggleBone.flags & 0x80) > 0 && (theMdlFileData.version == 48 || theMdlFileData.version == 49))
			{
				aBone.theJiggleBone.boingImpactSpeed = theInputFileReader.ReadSingle();
				aBone.theJiggleBone.boingImpactAngle = theInputFileReader.ReadSingle();
				aBone.theJiggleBone.boingDampingRate = theInputFileReader.ReadSingle();
				aBone.theJiggleBone.boingFrequency = theInputFileReader.ReadSingle();
				aBone.theJiggleBone.boingAmplitude = theInputFileReader.ReadSingle();
			}
		}
	}

	public void ReadBoneControllers()
	{
		if (theMdlFileData.boneControllerCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.boneControllerOffset, SeekOrigin.Begin);
		theMdlFileData.theBoneControllers = new List<SourceMdlBoneController>();
		checked
		{
			int num = theMdlFileData.boneControllerCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long boneControllerInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlBoneController aBoneController = new SourceMdlBoneController();
				aBoneController.boneIndex = theInputFileReader.ReadInt32();
				aBoneController.type = theInputFileReader.ReadInt32();
				aBoneController.startBlah = theInputFileReader.ReadSingle();
				aBoneController.endBlah = theInputFileReader.ReadSingle();
				aBoneController.restIndex = theInputFileReader.ReadInt32();
				aBoneController.inputField = theInputFileReader.ReadInt32();
				if (theMdlFileData.version > 10)
				{
					int num2 = aBoneController.unused.Length - 1;
					for (int x = 0; x <= num2; x++)
					{
						aBoneController.unused[x] = theInputFileReader.ReadInt32();
					}
				}
				theMdlFileData.theBoneControllers.Add(aBoneController);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	public void ReadAttachments()
	{
		if (theMdlFileData.localAttachmentCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.localAttachmentOffset, SeekOrigin.Begin);
		theMdlFileData.theAttachments = new List<SourceMdlAttachment>();
		checked
		{
			int num = theMdlFileData.localAttachmentCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long attachmentInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlAttachment anAttachment = new SourceMdlAttachment();
				if (theMdlFileData.version == 10)
				{
					anAttachment.name = theInputFileReader.ReadChars(32);
					anAttachment.theName = new string(anAttachment.name);
					anAttachment.theName = StringClass.ConvertFromNullTerminatedOrFullLengthString(anAttachment.theName);
					anAttachment.type = theInputFileReader.ReadInt32();
					anAttachment.bone = theInputFileReader.ReadInt32();
					anAttachment.attachmentPoint = new SourceVector();
					anAttachment.attachmentPoint.x = theInputFileReader.ReadSingle();
					anAttachment.attachmentPoint.y = theInputFileReader.ReadSingle();
					anAttachment.attachmentPoint.z = theInputFileReader.ReadSingle();
					int x = 0;
					do
					{
						anAttachment.vectors[x] = new SourceVector();
						anAttachment.vectors[x].x = theInputFileReader.ReadSingle();
						anAttachment.vectors[x].y = theInputFileReader.ReadSingle();
						anAttachment.vectors[x].z = theInputFileReader.ReadSingle();
						x++;
					}
					while (x <= 2);
				}
				else
				{
					anAttachment.nameOffset = theInputFileReader.ReadInt32();
					anAttachment.flags = theInputFileReader.ReadInt32();
					anAttachment.localBoneIndex = theInputFileReader.ReadInt32();
					anAttachment.localM11 = theInputFileReader.ReadSingle();
					anAttachment.localM12 = theInputFileReader.ReadSingle();
					anAttachment.localM13 = theInputFileReader.ReadSingle();
					anAttachment.localM14 = theInputFileReader.ReadSingle();
					anAttachment.localM21 = theInputFileReader.ReadSingle();
					anAttachment.localM22 = theInputFileReader.ReadSingle();
					anAttachment.localM23 = theInputFileReader.ReadSingle();
					anAttachment.localM24 = theInputFileReader.ReadSingle();
					anAttachment.localM31 = theInputFileReader.ReadSingle();
					anAttachment.localM32 = theInputFileReader.ReadSingle();
					anAttachment.localM33 = theInputFileReader.ReadSingle();
					anAttachment.localM34 = theInputFileReader.ReadSingle();
					int x2 = 0;
					do
					{
						anAttachment.unused[x2] = theInputFileReader.ReadInt32();
						x2++;
					}
					while (x2 <= 7);
				}
				theMdlFileData.theAttachments.Add(anAttachment);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (anAttachment.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(attachmentInputFileStreamPosition + anAttachment.nameOffset, SeekOrigin.Begin);
					anAttachment.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					anAttachment.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadHitboxSets()
	{
		if (theMdlFileData.hitboxSetCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.hitboxSetOffset, SeekOrigin.Begin);
		theMdlFileData.theHitboxSets = new List<SourceMdlHitboxSet>();
		checked
		{
			try
			{
				int num = theMdlFileData.hitboxSetCount - 1;
				for (int i = 0; i <= num; i++)
				{
					long hitboxSetInputFileStreamPosition = theInputFileReader.BaseStream.Position;
					SourceMdlHitboxSet aHitboxSet = new SourceMdlHitboxSet();
					aHitboxSet.nameOffset = theInputFileReader.ReadInt32();
					aHitboxSet.hitboxCount = theInputFileReader.ReadInt32();
					aHitboxSet.hitboxOffset = theInputFileReader.ReadInt32();
					theMdlFileData.theHitboxSets.Add(aHitboxSet);
					long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
					if (aHitboxSet.nameOffset > 0)
					{
						theInputFileReader.BaseStream.Seek(hitboxSetInputFileStreamPosition + aHitboxSet.nameOffset, SeekOrigin.Begin);
						aHitboxSet.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
					}
					else
					{
						aHitboxSet.theName = "";
					}
					ReadHitboxes(hitboxSetInputFileStreamPosition + aHitboxSet.hitboxOffset, aHitboxSet);
					theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
				}
			}
			catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
			{
				SourceMdlHitboxSet lastHitBoxSet = theMdlFileData.theHitboxSets[theMdlFileData.theHitboxSets.Count - 1];
				if (Operators.CompareString(lastHitBoxSet.theName, "", TextCompare: false) == 0 && lastHitBoxSet.theHitboxes != null && lastHitBoxSet.theHitboxes.Count == 0)
				{
					theMdlFileData.theHitboxSets.Remove(lastHitBoxSet);
				}
			}
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	private void ReadHitboxes(long hitboxOffsetInputFileStreamPosition, SourceMdlHitboxSet aHitboxSet)
	{
		if (aHitboxSet.hitboxCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(hitboxOffsetInputFileStreamPosition, SeekOrigin.Begin);
		aHitboxSet.theHitboxes = new List<SourceMdlHitbox>();
		checked
		{
			int num = aHitboxSet.hitboxCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long hitboxInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlHitbox aHitbox = new SourceMdlHitbox();
				aHitbox.boneIndex = theInputFileReader.ReadInt32();
				aHitbox.groupIndex = theInputFileReader.ReadInt32();
				aHitbox.boundingBoxMin.x = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMin.y = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMin.z = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMax.x = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMax.y = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMax.z = theInputFileReader.ReadSingle();
				aHitbox.nameOffset = theInputFileReader.ReadInt32();
				aHitbox.boundingBoxPitchYawRoll.z = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxPitchYawRoll.x = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxPitchYawRoll.y = theInputFileReader.ReadSingle();
				aHitbox.unknown = theInputFileReader.ReadSingle();
				int num2 = aHitbox.unused_VERSION49.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aHitbox.unused_VERSION49[x] = theInputFileReader.ReadInt32();
				}
				aHitboxSet.theHitboxes.Add(aHitbox);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aHitbox.nameOffset != 0 && (theMdlFileData.flexControllerUiOffset == 1279345491 || theMdlFileData.version == 49))
				{
					theInputFileReader.BaseStream.Seek(hitboxInputFileStreamPosition + aHitbox.nameOffset, SeekOrigin.Begin);
					aHitbox.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					aHitbox.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadBoneTableByName()
	{
		checked
		{
			if (theMdlFileData.boneTableByNameOffset != 0 && theMdlFileData.theBones != null)
			{
				theInputFileReader.BaseStream.Seek(theMdlFileData.boneTableByNameOffset, SeekOrigin.Begin);
				theMdlFileData.theBoneTableByName = new List<int>();
				int num = theMdlFileData.theBones.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					byte index = theInputFileReader.ReadByte();
					theMdlFileData.theBoneTableByName.Add(index);
				}
			}
		}
	}

	public void ReadLocalAnimationDescs()
	{
		theInputFileReader.BaseStream.Seek(theMdlFileData.localAnimationOffset, SeekOrigin.Begin);
		theMdlFileData.theAnimationDescs = new List<SourceMdlAnimationDesc49>();
		checked
		{
			int num = theMdlFileData.localAnimationCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long animInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlAnimationDesc49 anAnimationDesc = new SourceMdlAnimationDesc49();
				anAnimationDesc.theOffsetStart = theInputFileReader.BaseStream.Position;
				anAnimationDesc.baseHeaderOffset = theInputFileReader.ReadInt32();
				anAnimationDesc.nameOffset = theInputFileReader.ReadInt32();
				anAnimationDesc.fps = theInputFileReader.ReadSingle();
				anAnimationDesc.flags = theInputFileReader.ReadInt32();
				anAnimationDesc.frameCount = theInputFileReader.ReadInt32();
				anAnimationDesc.movementCount = theInputFileReader.ReadInt32();
				anAnimationDesc.movementOffset = theInputFileReader.ReadInt32();
				anAnimationDesc.ikRuleZeroFrameOffset_VERSION49 = theInputFileReader.ReadInt32();
				int num2 = anAnimationDesc.unused1.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					anAnimationDesc.unused1[x] = theInputFileReader.ReadInt32();
				}
				anAnimationDesc.animBlock = theInputFileReader.ReadInt32();
				anAnimationDesc.animOffset = theInputFileReader.ReadInt32();
				anAnimationDesc.ikRuleCount = theInputFileReader.ReadInt32();
				anAnimationDesc.ikRuleOffset = theInputFileReader.ReadInt32();
				anAnimationDesc.animblockIkRuleOffset = theInputFileReader.ReadInt32();
				anAnimationDesc.localHierarchyCount = theInputFileReader.ReadInt32();
				anAnimationDesc.localHierarchyOffset = theInputFileReader.ReadInt32();
				anAnimationDesc.sectionOffset = theInputFileReader.ReadInt32();
				anAnimationDesc.sectionFrameCount = theInputFileReader.ReadInt32();
				anAnimationDesc.spanFrameCount = theInputFileReader.ReadInt16();
				anAnimationDesc.spanCount = theInputFileReader.ReadInt16();
				anAnimationDesc.spanOffset = theInputFileReader.ReadInt32();
				anAnimationDesc.spanStallTime = theInputFileReader.ReadSingle();
				theMdlFileData.theAnimationDescs.Add(anAnimationDesc);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadAnimationDescName(animInputFileStreamPosition, anAnimationDesc);
				ReadAnimationDescSpanData(animInputFileStreamPosition, anAnimationDesc);
				ReadMdlMovements(animInputFileStreamPosition, anAnimationDesc);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadAnimationSections()
	{
		if (theMdlFileData.theAnimationDescs == null)
		{
			return;
		}
		checked
		{
			foreach (SourceMdlAnimationDesc49 anAnimationDesc in theMdlFileData.theAnimationDescs)
			{
				anAnimationDesc.theSectionsOfFrameAnim = new List<SourceAniFrameAnim49>();
				SourceAniFrameAnim49 aSectionOfFrameAnimation = new SourceAniFrameAnim49();
				anAnimationDesc.theSectionsOfFrameAnim.Add(aSectionOfFrameAnimation);
				anAnimationDesc.theSectionsOfAnimations = new List<List<SourceMdlAnimation>>();
				List<SourceMdlAnimation> aSectionOfAnimation = new List<SourceMdlAnimation>();
				anAnimationDesc.theSectionsOfAnimations.Add(aSectionOfAnimation);
				if (anAnimationDesc.sectionOffset != 0 && anAnimationDesc.sectionFrameCount > 0)
				{
					theMdlFileData.theSectionFrameCount = anAnimationDesc.sectionFrameCount;
					if (theMdlFileData.theSectionFrameMinFrameCount >= anAnimationDesc.frameCount)
					{
						theMdlFileData.theSectionFrameMinFrameCount = anAnimationDesc.frameCount - 1;
					}
					int sectionCount = (int)((double)anAnimationDesc.frameCount / (double)anAnimationDesc.sectionFrameCount) + 2;
					int num = sectionCount - 1;
					for (int sectionIndex = 1; sectionIndex <= num; sectionIndex++)
					{
						aSectionOfFrameAnimation = new SourceAniFrameAnim49();
						anAnimationDesc.theSectionsOfFrameAnim.Add(aSectionOfFrameAnimation);
						aSectionOfAnimation = new List<SourceMdlAnimation>();
						anAnimationDesc.theSectionsOfAnimations.Add(aSectionOfAnimation);
					}
					long offset = anAnimationDesc.theOffsetStart + anAnimationDesc.sectionOffset;
					if (offset != theInputFileReader.BaseStream.Position)
					{
						theInputFileReader.BaseStream.Seek(offset, SeekOrigin.Begin);
					}
					anAnimationDesc.theSections = new List<SourceMdlAnimationSection>();
					int num2 = sectionCount - 1;
					for (int i = 0; i <= num2; i++)
					{
						ReadMdlAnimationSection(anAnimationDesc);
					}
				}
			}
		}
	}

	public void ReadAnimationMdlBlocks()
	{
		if (theMdlFileData.theAnimationDescs == null)
		{
			return;
		}
		checked
		{
			foreach (SourceMdlAnimationDesc49 anAnimationDesc in theMdlFileData.theAnimationDescs)
			{
				{
					long animInputFileStreamPosition = anAnimationDesc.theOffsetStart;
					if (anAnimationDesc.theSections != null && anAnimationDesc.theSections.Count > 0)
					{
						int sectionCount = anAnimationDesc.theSections.Count;
						int num = sectionCount - 1;
						for (int sectionIndex = 0; sectionIndex <= num; sectionIndex++)
						{
							SourceMdlAnimationSection section = anAnimationDesc.theSections[sectionIndex];
							if (section.animBlock == 0)
							{
								long adjustedAnimOffset = section.animOffset + (anAnimationDesc.animOffset - anAnimationDesc.theSections[0].animOffset);
								ReadAnimationFrames(sectionFrameCount: (sectionIndex >= sectionCount - 2) ? (anAnimationDesc.frameCount - (sectionCount - 2) * anAnimationDesc.sectionFrameCount) : anAnimationDesc.sectionFrameCount, animInputFileStreamPosition: animInputFileStreamPosition + adjustedAnimOffset, anAnimationDesc: anAnimationDesc, sectionIndex: sectionIndex, lastSectionIsBeingRead: (sectionIndex >= sectionCount - 2) | (anAnimationDesc.frameCount == (sectionIndex + 1) * anAnimationDesc.sectionFrameCount));
							}
						}
					}
					else if (anAnimationDesc.animBlock == 0)
					{
						int sectionIndex = 0;
						ReadAnimationFrames(animInputFileStreamPosition + anAnimationDesc.animOffset, anAnimationDesc, anAnimationDesc.frameCount, sectionIndex, lastSectionIsBeingRead: true);
					}
					if (theMdlFileData.version == 44 || anAnimationDesc.animBlock == 0)
					{
						ReadMdlIkRules(animInputFileStreamPosition, anAnimationDesc);
						ReadLocalHierarchies(animInputFileStreamPosition, anAnimationDesc);
					}
				}
			}
		}
	}

	protected void ReadAnimationDescName(long animInputFileStreamPosition, SourceMdlAnimationDesc49 anAnimationDesc)
	{
		checked
		{
			if (anAnimationDesc.nameOffset != 0)
			{
				theInputFileReader.BaseStream.Seek(animInputFileStreamPosition + anAnimationDesc.nameOffset, SeekOrigin.Begin);
				anAnimationDesc.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				if (anAnimationDesc.theName.StartsWith("a_../") || anAnimationDesc.theName.StartsWith("a_..\\"))
				{
					anAnimationDesc.theName = anAnimationDesc.theName.Remove(0, 5);
					anAnimationDesc.theName = Path.Combine(FileManager.GetPath(anAnimationDesc.theName), "a_" + Path.GetFileName(anAnimationDesc.theName));
				}
			}
			else
			{
				anAnimationDesc.theName = "";
			}
		}
	}

	protected long ReadAnimationDescSpanData(long animInputFileStreamPosition, SourceMdlAnimationDesc49 anAnimationDesc)
	{
		long fileOffsetEnd = 0L;
		checked
		{
			if (anAnimationDesc.spanFrameCount != 0 || anAnimationDesc.spanCount != 0 || anAnimationDesc.spanOffset != 0 || anAnimationDesc.spanStallTime != 0f)
			{
				long fileOffsetStart = animInputFileStreamPosition + anAnimationDesc.spanOffset;
				fileOffsetEnd = animInputFileStreamPosition + anAnimationDesc.spanOffset - 1;
				int num = theMdlFileData.theBones.Count - 1;
				for (int boneIndex = 0; boneIndex <= num; boneIndex++)
				{
					SourceMdlBone aBone = theMdlFileData.theBones[boneIndex];
					if ((aBone.flags & 0x200000) > 0)
					{
						fileOffsetEnd += anAnimationDesc.spanCount * 6;
					}
					if ((aBone.flags & 0x400000) > 0)
					{
						fileOffsetEnd += anAnimationDesc.spanCount * 8;
					}
					if ((aBone.flags & 0x800000) > 0)
					{
						fileOffsetEnd += anAnimationDesc.spanCount * 4;
					}
				}
				theMdlFileData.theAnimBlockSizeNoStallOptionIsUsed = true;
			}
			return fileOffsetEnd;
		}
	}

	protected void ReadAnimationFrames(long animInputFileStreamPosition, SourceMdlAnimationDesc49 anAnimationDesc, int sectionFrameCount, int sectionIndex, bool lastSectionIsBeingRead)
	{
		if ((anAnimationDesc.flags & 0x40) != 0)
		{
			ReadAnimationFrameByBone(animInputFileStreamPosition, anAnimationDesc, sectionFrameCount, sectionIndex, lastSectionIsBeingRead);
		}
		else
		{
			ReadMdlAnimation(animInputFileStreamPosition, anAnimationDesc, sectionFrameCount, sectionIndex, lastSectionIsBeingRead);
		}
	}

	protected void ReadAnimationFrameByBone(long animInputFileStreamPosition, SourceMdlAnimationDesc49 anAnimationDesc, int sectionFrameCount, int sectionIndex, bool lastSectionIsBeingRead)
	{
		theInputFileReader.BaseStream.Seek(animInputFileStreamPosition, SeekOrigin.Begin);
		long fileOffsetStart = theInputFileReader.BaseStream.Position;
		SourceAniFrameAnim49 aSectionOfAnimation = anAnimationDesc.theSectionsOfFrameAnim[sectionIndex];
		int boneCount = theMdlFileData.theBones.Count;
		checked
		{
			long animFrameInputFileStreamPosition = theInputFileReader.BaseStream.Position;
			fileOffsetStart = theInputFileReader.BaseStream.Position;
			aSectionOfAnimation.constantsOffset = theInputFileReader.ReadInt32();
			aSectionOfAnimation.frameOffset = theInputFileReader.ReadInt32();
			aSectionOfAnimation.frameLength = theInputFileReader.ReadInt32();
			int num = aSectionOfAnimation.unused.Length - 1;
			for (int x = 0; x <= num; x++)
			{
				aSectionOfAnimation.unused[x] = theInputFileReader.ReadInt32();
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			fileOffsetStart = theInputFileReader.BaseStream.Position;
			aSectionOfAnimation.theBoneFlags = new List<byte>();
			int num2 = boneCount - 1;
			for (int boneIndex = 0; boneIndex <= num2; boneIndex++)
			{
				byte boneFlag = theInputFileReader.ReadByte();
				aSectionOfAnimation.theBoneFlags.Add(boneFlag);
			}
			fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
			if (aSectionOfAnimation.constantsOffset != 0)
			{
				theInputFileReader.BaseStream.Seek(animFrameInputFileStreamPosition + aSectionOfAnimation.constantsOffset, SeekOrigin.Begin);
				fileOffsetStart = theInputFileReader.BaseStream.Position;
				aSectionOfAnimation.theBoneConstantInfos = new List<BoneConstantInfo49>();
				int num3 = boneCount - 1;
				for (int i = 0; i <= num3; i++)
				{
					BoneConstantInfo49 aBoneConstantInfo = new BoneConstantInfo49();
					aSectionOfAnimation.theBoneConstantInfos.Add(aBoneConstantInfo);
					byte boneFlag = aSectionOfAnimation.theBoneFlags[i];
					if ((boneFlag & 0x40) > 0)
					{
						aBoneConstantInfo.theConstantRotation2 = new SourceQuaternion48bitsViaBytes();
						aBoneConstantInfo.theConstantRotation2.theBytes = theInputFileReader.ReadBytes(6);
					}
					if ((boneFlag & 0x20) > 0)
					{
						aBoneConstantInfo.theConstantPosition2 = new SourceVector();
						aBoneConstantInfo.theConstantPosition2.x = theInputFileReader.ReadSingle();
						aBoneConstantInfo.theConstantPosition2.y = theInputFileReader.ReadSingle();
						aBoneConstantInfo.theConstantPosition2.z = theInputFileReader.ReadSingle();
					}
					if ((boneFlag & 2) > 0)
					{
						aBoneConstantInfo.theConstantRawRot = new SourceQuaternion48bits();
						aBoneConstantInfo.theConstantRawRot.theXInput = theInputFileReader.ReadUInt16();
						aBoneConstantInfo.theConstantRawRot.theYInput = theInputFileReader.ReadUInt16();
						aBoneConstantInfo.theConstantRawRot.theZWInput = theInputFileReader.ReadUInt16();
					}
					if ((boneFlag & 1) > 0)
					{
						aBoneConstantInfo.theConstantRawPos = new SourceVector48bits();
						aBoneConstantInfo.theConstantRawPos.theXInput.the16BitValue = theInputFileReader.ReadUInt16();
						aBoneConstantInfo.theConstantRawPos.theYInput.the16BitValue = theInputFileReader.ReadUInt16();
						aBoneConstantInfo.theConstantRawPos.theZInput.the16BitValue = theInputFileReader.ReadUInt16();
					}
				}
				if (theInputFileReader.BaseStream.Position > fileOffsetStart)
				{
					fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
					FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
				}
			}
			if (aSectionOfAnimation.frameLength <= 0 || aSectionOfAnimation.frameOffset == 0)
			{
				return;
			}
			theInputFileReader.BaseStream.Seek(animFrameInputFileStreamPosition + aSectionOfAnimation.frameOffset, SeekOrigin.Begin);
			fileOffsetStart = theInputFileReader.BaseStream.Position;
			aSectionOfAnimation.theBoneFrameDataInfos = new List<List<BoneFrameDataInfo49>>();
			int adjustedFrameCount = ((!lastSectionIsBeingRead) ? (sectionFrameCount + 1) : sectionFrameCount);
			int num4 = adjustedFrameCount - 1;
			for (int frameIndex = 0; frameIndex <= num4; frameIndex++)
			{
				List<BoneFrameDataInfo49> aBoneFrameDataInfoList = new List<BoneFrameDataInfo49>();
				if (lastSectionIsBeingRead || frameIndex < adjustedFrameCount - 1)
				{
					aSectionOfAnimation.theBoneFrameDataInfos.Add(aBoneFrameDataInfoList);
				}
				long boneFrameDataStartInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				int num5 = boneCount - 1;
				for (int j = 0; j <= num5; j++)
				{
					BoneFrameDataInfo49 aBoneFrameDataInfo = new BoneFrameDataInfo49();
					aBoneFrameDataInfoList.Add(aBoneFrameDataInfo);
					byte boneFlag = aSectionOfAnimation.theBoneFlags[j];
					if ((boneFlag & 0x80) > 0)
					{
						aBoneFrameDataInfo.theAnimRotationUnknown = new SourceQuaternion48bitsViaBytes();
						aBoneFrameDataInfo.theAnimRotationUnknown.theBytes = theInputFileReader.ReadBytes(6);
					}
					if ((boneFlag & 8) > 0)
					{
						aBoneFrameDataInfo.theAnimRotation = new SourceQuaternion48bits();
						aBoneFrameDataInfo.theAnimRotation.theXInput = theInputFileReader.ReadUInt16();
						aBoneFrameDataInfo.theAnimRotation.theYInput = theInputFileReader.ReadUInt16();
						aBoneFrameDataInfo.theAnimRotation.theZWInput = theInputFileReader.ReadUInt16();
					}
					if ((boneFlag & 4) > 0)
					{
						aBoneFrameDataInfo.theAnimPosition = new SourceVector48bits();
						aBoneFrameDataInfo.theAnimPosition.theXInput.the16BitValue = theInputFileReader.ReadUInt16();
						aBoneFrameDataInfo.theAnimPosition.theYInput.the16BitValue = theInputFileReader.ReadUInt16();
						aBoneFrameDataInfo.theAnimPosition.theZInput.the16BitValue = theInputFileReader.ReadUInt16();
					}
					if ((boneFlag & 0x10) > 0)
					{
						aBoneFrameDataInfo.theFullAnimPosition = new SourceVector();
						aBoneFrameDataInfo.theFullAnimPosition.x = theInputFileReader.ReadSingle();
						aBoneFrameDataInfo.theFullAnimPosition.y = theInputFileReader.ReadSingle();
						aBoneFrameDataInfo.theFullAnimPosition.z = theInputFileReader.ReadSingle();
					}
				}
			}
			fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			string text = "aSectionOfAnimation.theBoneFrameDataInfos " + aSectionOfAnimation.theBoneFrameDataInfos.Count;
			if (!lastSectionIsBeingRead)
			{
				text += " plus an extra unused aBoneFrameDataInfo";
			}
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	protected void ReadMdlAnimation(long animInputFileStreamPosition, SourceMdlAnimationDesc49 anAnimationDesc, int sectionFrameCount, int sectionIndex, bool lastSectionIsBeingRead)
	{
		theInputFileReader.BaseStream.Seek(animInputFileStreamPosition, SeekOrigin.Begin);
		List<SourceMdlAnimation> aSectionOfAnimation = anAnimationDesc.theSectionsOfAnimations[sectionIndex];
		int boneCount = ((theMdlFileData.theBones == null) ? 1 : theMdlFileData.theBones.Count);
		checked
		{
			int num = boneCount - 1;
			byte boneIndex = default;
			long rotValuePointerInputFileStreamPosition = default;
			long posValuePointerInputFileStreamPosition = default;
			for (int j = 0; j <= num; j++)
			{
				long animationInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				boneIndex = theInputFileReader.ReadByte();
				if (boneIndex == byte.MaxValue)
				{
					theInputFileReader.ReadByte();
					theInputFileReader.ReadInt16();
					long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
					break;
				}
				if (boneIndex >= boneCount)
				{
					break;
				}
				SourceMdlAnimation anAnimation = new SourceMdlAnimation();
				aSectionOfAnimation.Add(anAnimation);
				anAnimation.boneIndex = boneIndex;
				anAnimation.flags = theInputFileReader.ReadByte();
				anAnimation.nextSourceMdlAnimationOffset = theInputFileReader.ReadInt16();
				if ((anAnimation.flags & 0x20) > 0)
				{
					anAnimation.theRot64bits = new SourceQuaternion64bits();
					anAnimation.theRot64bits.theBytes = theInputFileReader.ReadBytes(8);
				}
				if ((anAnimation.flags & 2) > 0)
				{
					anAnimation.theRot48bits = new SourceQuaternion48bits();
					anAnimation.theRot48bits.theXInput = theInputFileReader.ReadUInt16();
					anAnimation.theRot48bits.theYInput = theInputFileReader.ReadUInt16();
					anAnimation.theRot48bits.theZWInput = theInputFileReader.ReadUInt16();
				}
				if ((anAnimation.flags & 1) > 0)
				{
					anAnimation.thePos = new SourceVector48bits();
					anAnimation.thePos.theXInput.the16BitValue = theInputFileReader.ReadUInt16();
					anAnimation.thePos.theYInput.the16BitValue = theInputFileReader.ReadUInt16();
					anAnimation.thePos.theZInput.the16BitValue = theInputFileReader.ReadUInt16();
				}
				long animValuePointerInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if ((anAnimation.flags & 8) > 0)
				{
					rotValuePointerInputFileStreamPosition = theInputFileReader.BaseStream.Position;
					anAnimation.theRotV = new SourceMdlAnimationValuePointer();
					anAnimation.theRotV.animXValueOffset = theInputFileReader.ReadInt16();
					if (anAnimation.theRotV.theAnimXValues == null)
					{
						anAnimation.theRotV.theAnimXValues = new List<SourceMdlAnimationValue>();
					}
					anAnimation.theRotV.animYValueOffset = theInputFileReader.ReadInt16();
					if (anAnimation.theRotV.theAnimYValues == null)
					{
						anAnimation.theRotV.theAnimYValues = new List<SourceMdlAnimationValue>();
					}
					anAnimation.theRotV.animZValueOffset = theInputFileReader.ReadInt16();
					if (anAnimation.theRotV.theAnimZValues == null)
					{
						anAnimation.theRotV.theAnimZValues = new List<SourceMdlAnimationValue>();
					}
				}
				if ((anAnimation.flags & 4) > 0)
				{
					posValuePointerInputFileStreamPosition = theInputFileReader.BaseStream.Position;
					anAnimation.thePosV = new SourceMdlAnimationValuePointer();
					anAnimation.thePosV.animXValueOffset = theInputFileReader.ReadInt16();
					if (anAnimation.thePosV.theAnimXValues == null)
					{
						anAnimation.thePosV.theAnimXValues = new List<SourceMdlAnimationValue>();
					}
					anAnimation.thePosV.animYValueOffset = theInputFileReader.ReadInt16();
					if (anAnimation.thePosV.theAnimYValues == null)
					{
						anAnimation.thePosV.theAnimYValues = new List<SourceMdlAnimationValue>();
					}
					anAnimation.thePosV.animZValueOffset = theInputFileReader.ReadInt16();
					if (anAnimation.thePosV.theAnimZValues == null)
					{
						anAnimation.thePosV.theAnimZValues = new List<SourceMdlAnimationValue>();
					}
				}
				if ((anAnimation.flags & 8) > 0)
				{
					if (anAnimation.theRotV.animXValueOffset > 0)
					{
						ReadMdlAnimValues(rotValuePointerInputFileStreamPosition + anAnimation.theRotV.animXValueOffset, sectionFrameCount, lastSectionIsBeingRead, anAnimation.theRotV.theAnimXValues, "anAnimation.theRotV.theAnimXValues");
					}
					if (anAnimation.theRotV.animYValueOffset > 0)
					{
						ReadMdlAnimValues(rotValuePointerInputFileStreamPosition + anAnimation.theRotV.animYValueOffset, sectionFrameCount, lastSectionIsBeingRead, anAnimation.theRotV.theAnimYValues, "anAnimation.theRotV.theAnimYValues");
					}
					if (anAnimation.theRotV.animZValueOffset > 0)
					{
						ReadMdlAnimValues(rotValuePointerInputFileStreamPosition + anAnimation.theRotV.animZValueOffset, sectionFrameCount, lastSectionIsBeingRead, anAnimation.theRotV.theAnimZValues, "anAnimation.theRotV.theAnimZValues");
					}
				}
				if ((anAnimation.flags & 4) > 0)
				{
					if (anAnimation.thePosV.animXValueOffset > 0)
					{
						ReadMdlAnimValues(posValuePointerInputFileStreamPosition + anAnimation.thePosV.animXValueOffset, sectionFrameCount, lastSectionIsBeingRead, anAnimation.thePosV.theAnimXValues, "anAnimation.thePosV.theAnimXValues");
					}
					if (anAnimation.thePosV.animYValueOffset > 0)
					{
						ReadMdlAnimValues(posValuePointerInputFileStreamPosition + anAnimation.thePosV.animYValueOffset, sectionFrameCount, lastSectionIsBeingRead, anAnimation.thePosV.theAnimYValues, "anAnimation.thePosV.theAnimYValues");
					}
					if (anAnimation.thePosV.animZValueOffset > 0)
					{
						ReadMdlAnimValues(posValuePointerInputFileStreamPosition + anAnimation.thePosV.animZValueOffset, sectionFrameCount, lastSectionIsBeingRead, anAnimation.thePosV.theAnimZValues, "anAnimation.thePosV.theAnimZValues");
					}
				}
				if (anAnimation.nextSourceMdlAnimationOffset == 0)
				{
					break;
				}
				long nextAnimationInputFileStreamPosition = animationInputFileStreamPosition + anAnimation.nextSourceMdlAnimationOffset;
				if (nextAnimationInputFileStreamPosition < theInputFileReader.BaseStream.Position)
				{
					break;
				}
				theInputFileReader.BaseStream.Seek(nextAnimationInputFileStreamPosition, SeekOrigin.Begin);
			}
			if (boneIndex != byte.MaxValue)
			{
				theInputFileReader.ReadByte();
				theInputFileReader.ReadByte();
				theInputFileReader.ReadInt16();
				long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			}
		}
	}

	private void ReadMdlAnimValues(long animValuesInputFileStreamPosition, int frameCount, bool lastSectionIsBeingRead, List<SourceMdlAnimationValue> theAnimValues, string debugDescription)
	{
		SourceMdlAnimationValue animValue = default;
		theInputFileReader.BaseStream.Seek(animValuesInputFileStreamPosition, SeekOrigin.Begin);
		int frameCountRemainingToBeChecked = frameCount;
		int accumulatedTotal = 0;
		checked
		{
			while (frameCountRemainingToBeChecked > 0)
			{
				animValue.value = theInputFileReader.ReadInt16();
				byte currentTotal = animValue.total;
				accumulatedTotal += currentTotal;
				if (currentTotal == 0)
				{
					break;
				}
				frameCountRemainingToBeChecked -= currentTotal;
				theAnimValues.Add(animValue);
				byte validCount = animValue.valid;
				int num = validCount;
				for (int i = 1; i <= num; i++)
				{
					animValue.value = theInputFileReader.ReadInt16();
					theAnimValues.Add(animValue);
				}
			}
			if (!lastSectionIsBeingRead && accumulatedTotal == frameCount)
			{
				theInputFileReader.ReadInt16();
				theInputFileReader.ReadInt16();
			}
		}
	}

	protected long ReadMdlIkRules(long animInputFileStreamPosition, SourceMdlAnimationDesc49 anAnimationDesc)
	{
		checked
		{
			if (anAnimationDesc.ikRuleCount > 0)
			{
				if (theMdlFileData.version < 48 || anAnimationDesc.animBlock <= 0 || anAnimationDesc.animblockIkRuleOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(animInputFileStreamPosition + anAnimationDesc.ikRuleOffset, SeekOrigin.Begin);
				}
				anAnimationDesc.theIkRules = new List<SourceMdlIkRule>();
				int num = anAnimationDesc.ikRuleCount - 1;
				for (int ikRuleIndex = 0; ikRuleIndex <= num; ikRuleIndex++)
				{
					long ikRuleInputFileStreamPosition = theInputFileReader.BaseStream.Position;
					SourceMdlIkRule anIkRule = new SourceMdlIkRule();
					anIkRule.index = theInputFileReader.ReadInt32();
					anIkRule.type = theInputFileReader.ReadInt32();
					anIkRule.chain = theInputFileReader.ReadInt32();
					anIkRule.bone = theInputFileReader.ReadInt32();
					anIkRule.slot = theInputFileReader.ReadInt32();
					anIkRule.height = theInputFileReader.ReadSingle();
					anIkRule.radius = theInputFileReader.ReadSingle();
					anIkRule.floor = theInputFileReader.ReadSingle();
					anIkRule.pos = new SourceVector();
					anIkRule.pos.x = theInputFileReader.ReadSingle();
					anIkRule.pos.y = theInputFileReader.ReadSingle();
					anIkRule.pos.z = theInputFileReader.ReadSingle();
					anIkRule.q = new SourceQuaternion();
					anIkRule.q.x = theInputFileReader.ReadSingle();
					anIkRule.q.y = theInputFileReader.ReadSingle();
					anIkRule.q.z = theInputFileReader.ReadSingle();
					anIkRule.q.w = theInputFileReader.ReadSingle();
					anIkRule.compressedIkErrorOffset = theInputFileReader.ReadInt32();
					anIkRule.unused2 = theInputFileReader.ReadInt32();
					anIkRule.ikErrorIndexStart = theInputFileReader.ReadInt32();
					anIkRule.ikErrorOffset = theInputFileReader.ReadInt32();
					anIkRule.influenceStart = theInputFileReader.ReadSingle();
					anIkRule.influencePeak = theInputFileReader.ReadSingle();
					anIkRule.influenceTail = theInputFileReader.ReadSingle();
					anIkRule.influenceEnd = theInputFileReader.ReadSingle();
					anIkRule.unused3 = theInputFileReader.ReadSingle();
					anIkRule.contact = theInputFileReader.ReadSingle();
					anIkRule.drop = theInputFileReader.ReadSingle();
					anIkRule.top = theInputFileReader.ReadSingle();
					anIkRule.unused6 = theInputFileReader.ReadInt32();
					anIkRule.unused7 = theInputFileReader.ReadInt32();
					anIkRule.unused8 = theInputFileReader.ReadInt32();
					anIkRule.attachmentNameOffset = theInputFileReader.ReadInt32();
					int num2 = anIkRule.unused.Length - 1;
					for (int x = 0; x <= num2; x++)
					{
						anIkRule.unused[x] = theInputFileReader.ReadInt32();
					}
					anAnimationDesc.theIkRules.Add(anIkRule);
					long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
					if (anIkRule.attachmentNameOffset != 0)
					{
						theInputFileReader.BaseStream.Seek(ikRuleInputFileStreamPosition + anIkRule.attachmentNameOffset, SeekOrigin.Begin);
						anIkRule.theAttachmentName = FileManager.ReadNullTerminatedString(theInputFileReader);
					}
					else
					{
						anIkRule.theAttachmentName = "";
					}
					if (anIkRule.compressedIkErrorOffset != 0)
					{
						long compressedIkErrorsEndOffset = ReadCompressedIkErrors(ikRuleInputFileStreamPosition, ikRuleIndex, anAnimationDesc);
					}
					theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
				}
				string description = "anAnimationDesc.theIkRules " + anAnimationDesc.theIkRules.Count;
				if (anAnimationDesc.animBlock > 0 && anAnimationDesc.animblockIkRuleOffset == 0)
				{
					description += "   [animblockIkRuleOffset = 0]";
				}
			}
			return 0L;
		}
	}

	private long ReadCompressedIkErrors(long ikRuleInputFileStreamPosition, int ikRuleIndex, SourceMdlAnimationDesc49 anAnimationDesc)
	{
		SourceMdlIkRule anIkRule = anAnimationDesc.theIkRules[ikRuleIndex];
		checked
		{
			theInputFileReader.BaseStream.Seek(ikRuleInputFileStreamPosition + anIkRule.compressedIkErrorOffset, SeekOrigin.Begin);
			long compressedIkErrorInputFileStreamPosition = theInputFileReader.BaseStream.Position;
			anIkRule.theCompressedIkError = new SourceMdlCompressedIkError();
			int num = anIkRule.theCompressedIkError.scale.Length - 1;
			for (int k = 0; k <= num; k++)
			{
				long kInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				anIkRule.theCompressedIkError.scale[k] = theInputFileReader.ReadSingle();
				long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			}
			int num2 = anIkRule.theCompressedIkError.offset.Length - 1;
			for (int i = 0; i <= num2; i++)
			{
				long kInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				anIkRule.theCompressedIkError.offset[i] = theInputFileReader.ReadInt16();
				long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			}
			if (theMdlFileData.version >= 48)
			{
				int num3 = anIkRule.theCompressedIkError.scale.Length - 1;
				for (int j = 0; j <= num3; j++)
				{
					if (anIkRule.theCompressedIkError.offset[j] > 0)
					{
						anIkRule.theCompressedIkError.theAnimValues[j] = new List<SourceMdlAnimationValue>();
						ReadMdlAnimValues(compressedIkErrorInputFileStreamPosition + anIkRule.theCompressedIkError.offset[j], anAnimationDesc.frameCount, lastSectionIsBeingRead: true, anIkRule.theCompressedIkError.theAnimValues[j], "anIkRule.theCompressedIkError.theAnimValues(" + j + ")");
					}
				}
			}
			return theInputFileReader.BaseStream.Position - 1;
		}
	}

	protected void ReadMdlAnimationSection(SourceMdlAnimationDesc49 anAnimationDesc)
	{
		checked
		{
			SourceMdlAnimationSection anAnimSection = new SourceMdlAnimationSection();
			anAnimSection.animBlock = theInputFileReader.ReadInt32();
			anAnimSection.animOffset = theInputFileReader.ReadInt32();
			anAnimationDesc.theSections.Add(anAnimSection);
		}
	}

	protected void ReadMdlMovements(long animInputFileStreamPosition, SourceMdlAnimationDesc49 anAnimationDesc)
	{
		checked
		{
			if (anAnimationDesc.movementCount > 0)
			{
				theInputFileReader.BaseStream.Seek(animInputFileStreamPosition + anAnimationDesc.movementOffset, SeekOrigin.Begin);
				anAnimationDesc.theMovements = new List<SourceMdlMovement>();
				int num = anAnimationDesc.movementCount - 1;
				for (int j = 0; j <= num; j++)
				{
					long movementInputFileStreamPosition = theInputFileReader.BaseStream.Position;
					SourceMdlMovement aMovement = new SourceMdlMovement();
					aMovement.endframeIndex = theInputFileReader.ReadInt32();
					aMovement.motionFlags = theInputFileReader.ReadInt32();
					aMovement.v0 = theInputFileReader.ReadSingle();
					aMovement.v1 = theInputFileReader.ReadSingle();
					aMovement.angle = theInputFileReader.ReadSingle();
					aMovement.vector = new SourceVector();
					aMovement.vector.x = theInputFileReader.ReadSingle();
					aMovement.vector.y = theInputFileReader.ReadSingle();
					aMovement.vector.z = theInputFileReader.ReadSingle();
					aMovement.position = new SourceVector();
					aMovement.position.x = theInputFileReader.ReadSingle();
					aMovement.position.y = theInputFileReader.ReadSingle();
					aMovement.position.z = theInputFileReader.ReadSingle();
					anAnimationDesc.theMovements.Add(aMovement);
				}
			}
		}
	}

	protected long ReadLocalHierarchies(long animInputFileStreamPosition, SourceMdlAnimationDesc49 anAnimationDesc)
	{
		checked
		{
			if (anAnimationDesc.localHierarchyCount > 0)
			{
				theInputFileReader.BaseStream.Seek(animInputFileStreamPosition + anAnimationDesc.localHierarchyOffset, SeekOrigin.Begin);
				anAnimationDesc.theLocalHierarchies = new List<SourceMdlLocalHierarchy>();
				int num = anAnimationDesc.localHierarchyCount - 1;
				for (int j = 0; j <= num; j++)
				{
					long localHieararchyInputFileStreamPosition = theInputFileReader.BaseStream.Position;
					SourceMdlLocalHierarchy aLocalHierarchy = new SourceMdlLocalHierarchy();
					aLocalHierarchy.boneIndex = theInputFileReader.ReadInt32();
					aLocalHierarchy.boneNewParentIndex = theInputFileReader.ReadInt32();
					aLocalHierarchy.startInfluence = theInputFileReader.ReadSingle();
					aLocalHierarchy.peakInfluence = theInputFileReader.ReadSingle();
					aLocalHierarchy.tailInfluence = theInputFileReader.ReadSingle();
					aLocalHierarchy.endInfluence = theInputFileReader.ReadSingle();
					aLocalHierarchy.startFrameIndex = theInputFileReader.ReadInt32();
					aLocalHierarchy.localAnimOffset = theInputFileReader.ReadInt32();
					int num2 = aLocalHierarchy.unused.Length - 1;
					for (int x = 0; x <= num2; x++)
					{
						aLocalHierarchy.unused[x] = theInputFileReader.ReadInt32();
					}
					anAnimationDesc.theLocalHierarchies.Add(aLocalHierarchy);
				}
				long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
				FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
				return theInputFileReader.BaseStream.Position - 1;
			}
			long ReadLocalHierarchies = default;
			return ReadLocalHierarchies;
		}
	}

	public void ReadSequenceDescs()
	{
		if (theMdlFileData.localSequenceCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.localSequenceOffset, SeekOrigin.Begin);
			theMdlFileData.theSequenceDescs = new List<SourceMdlSequenceDesc>();
			int num = theMdlFileData.localSequenceCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long seqInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlSequenceDesc aSeqDesc = new SourceMdlSequenceDesc();
				aSeqDesc.baseHeaderOffset = theInputFileReader.ReadInt32();
				aSeqDesc.nameOffset = theInputFileReader.ReadInt32();
				aSeqDesc.activityNameOffset = theInputFileReader.ReadInt32();
				aSeqDesc.flags = theInputFileReader.ReadInt32();
				aSeqDesc.activity = theInputFileReader.ReadInt32();
				aSeqDesc.activityWeight = theInputFileReader.ReadInt32();
				aSeqDesc.eventCount = theInputFileReader.ReadInt32();
				aSeqDesc.eventOffset = theInputFileReader.ReadInt32();
				aSeqDesc.bbMin.x = theInputFileReader.ReadSingle();
				aSeqDesc.bbMin.y = theInputFileReader.ReadSingle();
				aSeqDesc.bbMin.z = theInputFileReader.ReadSingle();
				aSeqDesc.bbMax.x = theInputFileReader.ReadSingle();
				aSeqDesc.bbMax.y = theInputFileReader.ReadSingle();
				aSeqDesc.bbMax.z = theInputFileReader.ReadSingle();
				aSeqDesc.blendCount = theInputFileReader.ReadInt32();
				aSeqDesc.animIndexOffset = theInputFileReader.ReadInt32();
				aSeqDesc.movementIndex = theInputFileReader.ReadInt32();
				aSeqDesc.groupSize[0] = theInputFileReader.ReadInt32();
				aSeqDesc.groupSize[1] = theInputFileReader.ReadInt32();
				aSeqDesc.paramIndex[0] = theInputFileReader.ReadInt32();
				aSeqDesc.paramIndex[1] = theInputFileReader.ReadInt32();
				aSeqDesc.paramStart[0] = theInputFileReader.ReadSingle();
				aSeqDesc.paramStart[1] = theInputFileReader.ReadSingle();
				aSeqDesc.paramEnd[0] = theInputFileReader.ReadSingle();
				aSeqDesc.paramEnd[1] = theInputFileReader.ReadSingle();
				aSeqDesc.paramParent = theInputFileReader.ReadInt32();
				aSeqDesc.fadeInTime = theInputFileReader.ReadSingle();
				aSeqDesc.fadeOutTime = theInputFileReader.ReadSingle();
				aSeqDesc.localEntryNodeIndex = theInputFileReader.ReadInt32();
				aSeqDesc.localExitNodeIndex = theInputFileReader.ReadInt32();
				aSeqDesc.nodeFlags = theInputFileReader.ReadInt32();
				aSeqDesc.entryPhase = theInputFileReader.ReadSingle();
				aSeqDesc.exitPhase = theInputFileReader.ReadSingle();
				aSeqDesc.lastFrame = theInputFileReader.ReadSingle();
				aSeqDesc.nextSeq = theInputFileReader.ReadInt32();
				aSeqDesc.pose = theInputFileReader.ReadInt32();
				aSeqDesc.ikRuleCount = theInputFileReader.ReadInt32();
				aSeqDesc.autoLayerCount = theInputFileReader.ReadInt32();
				aSeqDesc.autoLayerOffset = theInputFileReader.ReadInt32();
				aSeqDesc.weightOffset = theInputFileReader.ReadInt32();
				aSeqDesc.poseKeyOffset = theInputFileReader.ReadInt32();
				aSeqDesc.ikLockCount = theInputFileReader.ReadInt32();
				aSeqDesc.ikLockOffset = theInputFileReader.ReadInt32();
				aSeqDesc.keyValueOffset = theInputFileReader.ReadInt32();
				aSeqDesc.keyValueSize = theInputFileReader.ReadInt32();
				aSeqDesc.cyclePoseIndex = theInputFileReader.ReadInt32();
				aSeqDesc.activityModifierOffset = 0;
				aSeqDesc.activityModifierCount = 0;
				if (theMdlFileData.version == 48 || theMdlFileData.version == 49)
				{
					aSeqDesc.activityModifierOffset = theInputFileReader.ReadInt32();
					aSeqDesc.activityModifierCount = theInputFileReader.ReadInt32();
					aSeqDesc.animTagOffset = theInputFileReader.ReadInt32();
					aSeqDesc.animTagCount = theInputFileReader.ReadInt32();
					aSeqDesc.rootDriverBoneIndex = theInputFileReader.ReadInt32();
					int x = 0;
					do
					{
						aSeqDesc.unused[x] = theInputFileReader.ReadInt32();
						x++;
					}
					while (x <= 1);
				}
				else
				{
					int x2 = 0;
					do
					{
						aSeqDesc.unused[x2] = theInputFileReader.ReadInt32();
						x2++;
					}
					while (x2 <= 6);
				}
				theMdlFileData.theSequenceDescs.Add(aSeqDesc);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aSeqDesc.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.nameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aSeqDesc.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aSeqDesc.theName = "";
				}
				if (aSeqDesc.activityNameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.activityNameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aSeqDesc.theActivityName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aSeqDesc.theActivityName = "";
				}
				if ((aSeqDesc.groupSize[0] > 1 || aSeqDesc.groupSize[1] > 1) && aSeqDesc.poseKeyOffset != 0)
				{
					ReadPoseKeys(seqInputFileStreamPosition, aSeqDesc);
				}
				if (aSeqDesc.eventCount > 0 && aSeqDesc.eventOffset != 0)
				{
					ReadEvents(seqInputFileStreamPosition, aSeqDesc);
				}
				if (aSeqDesc.autoLayerCount > 0 && aSeqDesc.autoLayerOffset != 0)
				{
					ReadAutoLayers(seqInputFileStreamPosition, aSeqDesc);
				}
				if (theMdlFileData.boneCount > 0 && aSeqDesc.weightOffset > 0)
				{
					ReadMdlAnimBoneWeights(seqInputFileStreamPosition, aSeqDesc);
				}
				if (aSeqDesc.ikLockCount > 0 && aSeqDesc.ikLockOffset != 0)
				{
					ReadSequenceIkLocks(seqInputFileStreamPosition, aSeqDesc);
				}
				if (aSeqDesc.groupSize[0] * aSeqDesc.groupSize[1] > 0 && aSeqDesc.animIndexOffset != 0)
				{
					ReadMdlAnimIndexes(seqInputFileStreamPosition, aSeqDesc);
				}
				if (aSeqDesc.keyValueSize > 0 && aSeqDesc.keyValueOffset != 0)
				{
					ReadSequenceKeyValues(seqInputFileStreamPosition, aSeqDesc);
				}
				if (aSeqDesc.activityModifierCount != 0 && aSeqDesc.activityModifierOffset != 0)
				{
					ReadActivityModifiers(seqInputFileStreamPosition, aSeqDesc);
				}
				if (aSeqDesc.animTagCount != 0 && aSeqDesc.animTagOffset != 0)
				{
					ReadAnimTags(seqInputFileStreamPosition, aSeqDesc);
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadPoseKeys(long seqInputFileStreamPosition, SourceMdlSequenceDesc aSeqDesc)
	{
		checked
		{
			int poseKeyCount = aSeqDesc.groupSize[0] + aSeqDesc.groupSize[1];
			theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.poseKeyOffset, SeekOrigin.Begin);
			aSeqDesc.thePoseKeys = new List<double>();
			int num = poseKeyCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long poseKeyInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				double aPoseKey = theInputFileReader.ReadSingle();
				aSeqDesc.thePoseKeys.Add(aPoseKey);
			}
		}
	}

	private void ReadEvents(long seqInputFileStreamPosition, SourceMdlSequenceDesc aSeqDesc)
	{
		int eventCount = aSeqDesc.eventCount;
		checked
		{
			theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.eventOffset, SeekOrigin.Begin);
			aSeqDesc.theEvents = new List<SourceMdlEvent>();
			int num = eventCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long eventInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlEvent anEvent = new SourceMdlEvent();
				anEvent.cycle = theInputFileReader.ReadSingle();
				anEvent.eventIndex = theInputFileReader.ReadInt32();
				anEvent.eventType = theInputFileReader.ReadInt32();
				int num2 = anEvent.options.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					anEvent.options[x] = theInputFileReader.ReadChar();
				}
				anEvent.nameOffset = theInputFileReader.ReadInt32();
				aSeqDesc.theEvents.Add(anEvent);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (anEvent.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(eventInputFileStreamPosition + anEvent.nameOffset, SeekOrigin.Begin);
					anEvent.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					anEvent.theName = anEvent.eventIndex.ToString();
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadAutoLayers(long seqInputFileStreamPosition, SourceMdlSequenceDesc aSeqDesc)
	{
		int autoLayerCount = aSeqDesc.autoLayerCount;
		checked
		{
			theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.autoLayerOffset, SeekOrigin.Begin);
			aSeqDesc.theAutoLayers = new List<SourceMdlAutoLayer>();
			int num = autoLayerCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long autoLayerInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlAutoLayer anAutoLayer = new SourceMdlAutoLayer();
				anAutoLayer.sequenceIndex = theInputFileReader.ReadInt16();
				anAutoLayer.poseIndex = theInputFileReader.ReadInt16();
				anAutoLayer.flags = theInputFileReader.ReadInt32();
				anAutoLayer.influenceStart = theInputFileReader.ReadSingle();
				anAutoLayer.influencePeak = theInputFileReader.ReadSingle();
				anAutoLayer.influenceTail = theInputFileReader.ReadSingle();
				anAutoLayer.influenceEnd = theInputFileReader.ReadSingle();
				aSeqDesc.theAutoLayers.Add(anAutoLayer);
				if (double.IsNaN(anAutoLayer.influenceStart))
				{
					anAutoLayer.influenceStart = 0.0;
				}
				if (double.IsNaN(anAutoLayer.influencePeak))
				{
					anAutoLayer.influencePeak = 0.0;
				}
				if (double.IsNaN(anAutoLayer.influenceTail))
				{
					anAutoLayer.influenceTail = 0.0;
				}
				if (double.IsNaN(anAutoLayer.influenceEnd))
				{
					anAutoLayer.influenceEnd = 0.0;
				}
			}
		}
	}

	private void ReadMdlAnimBoneWeights(long seqInputFileStreamPosition, SourceMdlSequenceDesc aSeqDesc)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.weightOffset, SeekOrigin.Begin);
			aSeqDesc.theBoneWeightsAreDefault = true;
			aSeqDesc.theBoneWeights = new List<double>();
			int num = theMdlFileData.boneCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long weightListInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				double anAnimBoneWeight = theInputFileReader.ReadSingle();
				aSeqDesc.theBoneWeights.Add(anAnimBoneWeight);
				if (anAnimBoneWeight != 1.0)
				{
					aSeqDesc.theBoneWeightsAreDefault = false;
				}
			}
		}
	}

	private void ReadSequenceIkLocks(long seqInputFileStreamPosition, SourceMdlSequenceDesc aSeqDesc)
	{
		int lockCount = aSeqDesc.ikLockCount;
		checked
		{
			theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.ikLockOffset, SeekOrigin.Begin);
			aSeqDesc.theIkLocks = new List<SourceMdlIkLock>();
			int num = lockCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long lockInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlIkLock anIkLock = new SourceMdlIkLock();
				anIkLock.chainIndex = theInputFileReader.ReadInt32();
				anIkLock.posWeight = theInputFileReader.ReadSingle();
				anIkLock.localQWeight = theInputFileReader.ReadSingle();
				anIkLock.flags = theInputFileReader.ReadInt32();
				int num2 = anIkLock.unused.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					anIkLock.unused[x] = theInputFileReader.ReadInt32();
				}
				aSeqDesc.theIkLocks.Add(anIkLock);
			}
		}
	}

	private void ReadMdlAnimIndexes(long seqInputFileStreamPosition, SourceMdlSequenceDesc aSeqDesc)
	{
		checked
		{
			int animIndexCount = aSeqDesc.groupSize[0] * aSeqDesc.groupSize[1];
			theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.animIndexOffset, SeekOrigin.Begin);
			aSeqDesc.theAnimDescIndexes = new List<short>();
			int num = animIndexCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long animIndexInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				short anAnimIndex = theInputFileReader.ReadInt16();
				aSeqDesc.theAnimDescIndexes.Add(anAnimIndex);
				if (theMdlFileData.theAnimationDescs != null && theMdlFileData.theAnimationDescs.Count > anAnimIndex)
				{
					theMdlFileData.theAnimationDescs[anAnimIndex].theAnimIsLinkedToSequence = true;
					theMdlFileData.theAnimationDescs[anAnimIndex].theLinkedSequences.Add(aSeqDesc);
				}
			}
		}
	}

	private void ReadSequenceKeyValues(long seqInputFileStreamPosition, SourceMdlSequenceDesc aSeqDesc)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.keyValueOffset, SeekOrigin.Begin);
			aSeqDesc.theKeyValues = FileManager.ReadNullTerminatedString(theInputFileReader);
		}
	}

	private void ReadActivityModifiers(long seqInputFileStreamPosition, SourceMdlSequenceDesc aSeqDesc)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.activityModifierOffset, SeekOrigin.Begin);
			int activityModifierCount = aSeqDesc.activityModifierCount;
			aSeqDesc.theActivityModifiers = new List<SourceMdlActivityModifier>();
			int num = activityModifierCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long activityModifierInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlActivityModifier anActivityModifier = new SourceMdlActivityModifier();
				anActivityModifier.nameOffset = theInputFileReader.ReadInt32();
				aSeqDesc.theActivityModifiers.Add(anActivityModifier);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (anActivityModifier.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(activityModifierInputFileStreamPosition + anActivityModifier.nameOffset, SeekOrigin.Begin);
					anActivityModifier.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					anActivityModifier.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadAnimTags(long seqInputFileStreamPosition, SourceMdlSequenceDesc aSeqDesc)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.animTagOffset, SeekOrigin.Begin);
			int animTagCount = aSeqDesc.animTagCount;
			aSeqDesc.theAnimTags = new List<SourceMdlAnimTag>();
			int num = animTagCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long animTagInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlAnimTag anAnimTag = new SourceMdlAnimTag();
				anAnimTag.tagIndex = theInputFileReader.ReadInt32();
				anAnimTag.cycle = theInputFileReader.ReadSingle();
				anAnimTag.nameOffset = theInputFileReader.ReadInt32();
				aSeqDesc.theAnimTags.Add(anAnimTag);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (anAnimTag.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(animTagInputFileStreamPosition + anAnimTag.nameOffset, SeekOrigin.Begin);
					anAnimTag.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					anAnimTag.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadLocalNodeNames()
	{
		if (theMdlFileData.localNodeCount <= 0 || theMdlFileData.localNodeNameOffset <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.localNodeNameOffset, SeekOrigin.Begin);
		theMdlFileData.theLocalNodeNames = new List<string>();
		checked
		{
			try
			{
				int num = theMdlFileData.localNodeCount - 1;
				for (int i = 0; i <= num; i++)
				{
					long localNodeNameInputFileStreamPosition = theInputFileReader.BaseStream.Position;
					int localNodeNameOffset = theInputFileReader.ReadInt32();
					long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
					string aLocalNodeName;
					if (localNodeNameOffset > 0)
					{
						theInputFileReader.BaseStream.Seek(localNodeNameOffset, SeekOrigin.Begin);
						aLocalNodeName = FileManager.ReadNullTerminatedString(theInputFileReader);
					}
					else
					{
						aLocalNodeName = "";
					}
					theMdlFileData.theLocalNodeNames.Add(aLocalNodeName);
					theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
				}
			}
			catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
			{
				string lastLocalNodeName = theMdlFileData.theLocalNodeNames[theMdlFileData.theLocalNodeNames.Count - 1];
				if (Operators.CompareString(lastLocalNodeName, "", TextCompare: false) == 0)
				{
					theMdlFileData.theLocalNodeNames.Remove(lastLocalNodeName);
				}
			}
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadLocalNodes()
	{
		if (theMdlFileData.localNodeCount <= 0 || theMdlFileData.localNodeOffset <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.localNodeOffset, SeekOrigin.Begin);
		theMdlFileData.theLocalNodes = new List<List<byte>>();
		checked
		{
			{
				int num = theMdlFileData.localNodeCount - 1;
				for (int i = 0; i <= num; i++)
				{
					List<byte> exitNodes = new List<byte>();
					int num2 = theMdlFileData.localNodeCount - 1;
					for (int j = 0; j <= num2; j++)
					{
						byte nodeValue = theInputFileReader.ReadByte();
						exitNodes.Add(nodeValue);
					}
					theMdlFileData.theLocalNodes.Add(exitNodes);
				}
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	public void ReadBodyParts()
	{
		if (theMdlFileData.bodyPartCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.bodyPartOffset, SeekOrigin.Begin);
		theMdlFileData.theBodyParts = new List<SourceMdlBodyPart>();
		checked
		{
			int num = theMdlFileData.bodyPartCount - 1;
			for (int bodyPartIndex = 0; bodyPartIndex <= num; bodyPartIndex++)
			{
				long bodyPartInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlBodyPart aBodyPart = new SourceMdlBodyPart();
				aBodyPart.nameOffset = theInputFileReader.ReadInt32();
				aBodyPart.modelCount = theInputFileReader.ReadInt32();
				aBodyPart.@base = theInputFileReader.ReadInt32();
				aBodyPart.modelOffset = theInputFileReader.ReadInt32();
				theMdlFileData.theBodyParts.Add(aBodyPart);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aBodyPart.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(bodyPartInputFileStreamPosition + aBodyPart.nameOffset, SeekOrigin.Begin);
					aBodyPart.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					aBodyPart.theName = "";
				}
				ReadModels(bodyPartInputFileStreamPosition, aBodyPart, bodyPartIndex);
				if (bodyPartIndex == theMdlFileData.bodyPartCount - 1)
				{
					FileManager.Align(theInputFileReader, theInputFileReader.BaseStream.Position - 1, 4);
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadModels(long bodyPartInputFileStreamPosition, SourceMdlBodyPart aBodyPart, int bodyPartIndex)
	{
		if (aBodyPart.modelCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(bodyPartInputFileStreamPosition + aBodyPart.modelOffset, SeekOrigin.Begin);
			aBodyPart.theModels = new List<SourceMdlModel>();
			int num = aBodyPart.modelCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long modelInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlModel aModel = new SourceMdlModel();
				aModel.name = theInputFileReader.ReadChars(64);
				aModel.type = theInputFileReader.ReadInt32();
				aModel.boundingRadius = theInputFileReader.ReadSingle();
				aModel.meshCount = theInputFileReader.ReadInt32();
				aModel.meshOffset = theInputFileReader.ReadInt32();
				aModel.vertexCount = theInputFileReader.ReadInt32();
				aModel.vertexOffset = theInputFileReader.ReadInt32();
				aModel.tangentOffset = theInputFileReader.ReadInt32();
				aModel.attachmentCount = theInputFileReader.ReadInt32();
				aModel.attachmentOffset = theInputFileReader.ReadInt32();
				aModel.eyeballCount = theInputFileReader.ReadInt32();
				aModel.eyeballOffset = theInputFileReader.ReadInt32();
				SourceMdlModelVertexData modelVertexData = new SourceMdlModelVertexData();
				modelVertexData.vertexDataP = theInputFileReader.ReadInt32();
				modelVertexData.tangentDataP = theInputFileReader.ReadInt32();
				aModel.vertexData = modelVertexData;
				int x = 0;
				do
				{
					aModel.unused[x] = theInputFileReader.ReadInt32();
					x++;
				}
				while (x <= 7);
				aBodyPart.theModels.Add(aModel);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadEyeballs(modelInputFileStreamPosition, aModel);
				ReadMeshes(modelInputFileStreamPosition, aModel);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
				string modelName = new string(aModel.name).Trim(new char[1]);
			}
		}
	}

	private void ReadMeshes(long modelInputFileStreamPosition, SourceMdlModel aModel)
	{
		if (aModel.meshCount <= 0 || aModel.meshOffset == 0)
		{
			return;
		}
		aModel.theMeshes = new List<SourceMdlMesh>();
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.meshOffset, SeekOrigin.Begin);
			int num = aModel.meshCount - 1;
			for (int meshIndex = 0; meshIndex <= num; meshIndex++)
			{
				long meshInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlMesh aMesh = new SourceMdlMesh();
				aMesh.materialIndex = theInputFileReader.ReadInt32();
				aMesh.modelOffset = theInputFileReader.ReadInt32();
				aMesh.vertexCount = theInputFileReader.ReadInt32();
				aMesh.vertexIndexStart = theInputFileReader.ReadInt32();
				aMesh.flexCount = theInputFileReader.ReadInt32();
				aMesh.flexOffset = theInputFileReader.ReadInt32();
				aMesh.materialType = theInputFileReader.ReadInt32();
				aMesh.materialParam = theInputFileReader.ReadInt32();
				aMesh.id = theInputFileReader.ReadInt32();
				aMesh.centerX = theInputFileReader.ReadSingle();
				aMesh.centerY = theInputFileReader.ReadSingle();
				aMesh.centerZ = theInputFileReader.ReadSingle();
				SourceMdlMeshVertexData meshVertexData = new SourceMdlMeshVertexData();
				meshVertexData.modelVertexDataP = theInputFileReader.ReadInt32();
				int num2 = SourceConstants.MAX_NUM_LODS - 1;
				for (int x = 0; x <= num2; x++)
				{
					meshVertexData.lodVertexCount[x] = theInputFileReader.ReadInt32();
				}
				aMesh.vertexData = meshVertexData;
				int x2 = 0;
				do
				{
					aMesh.unused[x2] = theInputFileReader.ReadInt32();
					x2++;
				}
				while (x2 <= 7);
				aModel.theMeshes.Add(aMesh);
				if (aMesh.materialType == 1)
				{
					aModel.theEyeballs[aMesh.materialParam].theTextureIndex = aMesh.materialIndex;
				}
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aMesh.flexCount > 0 && aMesh.flexOffset != 0)
				{
					ReadFlexes(meshInputFileStreamPosition, aMesh);
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadEyeballs(long modelInputFileStreamPosition, SourceMdlModel aModel)
	{
		if (aModel.eyeballCount <= 0 || aModel.eyeballOffset == 0)
		{
			return;
		}
		aModel.theEyeballs = new List<SourceMdlEyeball>();
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.eyeballOffset, SeekOrigin.Begin);
			int num = aModel.eyeballCount - 1;
			for (int k = 0; k <= num; k++)
			{
				long eyeballInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlEyeball anEyeball = new SourceMdlEyeball();
				anEyeball.nameOffset = theInputFileReader.ReadInt32();
				anEyeball.boneIndex = theInputFileReader.ReadInt32();
				anEyeball.org = new SourceVector();
				anEyeball.org.x = theInputFileReader.ReadSingle();
				anEyeball.org.y = theInputFileReader.ReadSingle();
				anEyeball.org.z = theInputFileReader.ReadSingle();
				anEyeball.zOffset = theInputFileReader.ReadSingle();
				anEyeball.radius = theInputFileReader.ReadSingle();
				anEyeball.up = new SourceVector();
				anEyeball.up.x = theInputFileReader.ReadSingle();
				anEyeball.up.y = theInputFileReader.ReadSingle();
				anEyeball.up.z = theInputFileReader.ReadSingle();
				anEyeball.forward = new SourceVector();
				anEyeball.forward.x = theInputFileReader.ReadSingle();
				anEyeball.forward.y = theInputFileReader.ReadSingle();
				anEyeball.forward.z = theInputFileReader.ReadSingle();
				anEyeball.texture = theInputFileReader.ReadInt32();
				anEyeball.unused1 = theInputFileReader.ReadInt32();
				anEyeball.irisScale = theInputFileReader.ReadSingle();
				anEyeball.unused2 = theInputFileReader.ReadInt32();
				anEyeball.upperFlexDesc[0] = theInputFileReader.ReadInt32();
				anEyeball.upperFlexDesc[1] = theInputFileReader.ReadInt32();
				anEyeball.upperFlexDesc[2] = theInputFileReader.ReadInt32();
				anEyeball.lowerFlexDesc[0] = theInputFileReader.ReadInt32();
				anEyeball.lowerFlexDesc[1] = theInputFileReader.ReadInt32();
				anEyeball.lowerFlexDesc[2] = theInputFileReader.ReadInt32();
				anEyeball.upperTarget[0] = theInputFileReader.ReadSingle();
				anEyeball.upperTarget[1] = theInputFileReader.ReadSingle();
				anEyeball.upperTarget[2] = theInputFileReader.ReadSingle();
				anEyeball.lowerTarget[0] = theInputFileReader.ReadSingle();
				anEyeball.lowerTarget[1] = theInputFileReader.ReadSingle();
				anEyeball.lowerTarget[2] = theInputFileReader.ReadSingle();
				anEyeball.upperLidFlexDesc = theInputFileReader.ReadInt32();
				anEyeball.lowerLidFlexDesc = theInputFileReader.ReadInt32();
				int num2 = anEyeball.unused.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					anEyeball.unused[x] = theInputFileReader.ReadInt32();
				}
				anEyeball.eyeballIsNonFacs = theInputFileReader.ReadByte();
				int num3 = anEyeball.unused3.Length - 1;
				for (int i = 0; i <= num3; i++)
				{
					anEyeball.unused3[i] = theInputFileReader.ReadChar();
				}
				int num4 = anEyeball.unused4.Length - 1;
				for (int j = 0; j <= num4; j++)
				{
					anEyeball.unused4[j] = theInputFileReader.ReadInt32();
				}
				aModel.theEyeballs.Add(anEyeball);
				anEyeball.theTextureIndex = -1;
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (anEyeball.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(eyeballInputFileStreamPosition + anEyeball.nameOffset, SeekOrigin.Begin);
					anEyeball.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					anEyeball.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			if (aModel.theEyeballs.Count > 0)
			{
				SourceMdlEyeball anEyeball2 = aModel.theEyeballs[0];
				SourceMdlBone aBone = theMdlFileData.theBones[anEyeball2.boneIndex];
				SourceVector tmp = MathModule.VectorIRotate(aModel.theEyeballs[0].up, aBone.poseToBoneColumn0, aBone.poseToBoneColumn1, aBone.poseToBoneColumn2, aBone.poseToBoneColumn3);
				if (tmp.y > 0.99 && tmp.y < 1.01)
				{
					theMdlFileData.theUpAxisYCommandWasUsed = true;
				}
			}
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	private void ReadFlexes(long meshInputFileStreamPosition, SourceMdlMesh aMesh)
	{
		aMesh.theFlexes = new List<SourceMdlFlex>();
		checked
		{
			theInputFileReader.BaseStream.Seek(meshInputFileStreamPosition + aMesh.flexOffset, SeekOrigin.Begin);
			int num = aMesh.flexCount - 1;
			for (int k = 0; k <= num; k++)
			{
				long flexInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlFlex aFlex = new SourceMdlFlex();
				aFlex.flexDescIndex = theInputFileReader.ReadInt32();
				aFlex.target0 = theInputFileReader.ReadSingle();
				aFlex.target1 = theInputFileReader.ReadSingle();
				aFlex.target2 = theInputFileReader.ReadSingle();
				aFlex.target3 = theInputFileReader.ReadSingle();
				aFlex.vertCount = theInputFileReader.ReadInt32();
				aFlex.vertOffset = theInputFileReader.ReadInt32();
				aFlex.flexDescPartnerIndex = theInputFileReader.ReadInt32();
				aFlex.vertAnimType = theInputFileReader.ReadByte();
				int num2 = aFlex.unusedChar.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aFlex.unusedChar[x] = theInputFileReader.ReadChar();
				}
				int num3 = aFlex.unused.Length - 1;
				for (int i = 0; i <= num3; i++)
				{
					aFlex.unused[i] = theInputFileReader.ReadInt32();
				}
				aMesh.theFlexes.Add(aFlex);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aFlex.vertCount > 0 && aFlex.vertOffset != 0)
				{
					ReadVertAnims(flexInputFileStreamPosition, aFlex);
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadVertAnims(long flexInputFileStreamPosition, SourceMdlFlex aFlex)
	{
		aFlex.theVertAnims = new List<SourceMdlVertAnim>();
		checked
		{
			theInputFileReader.BaseStream.Seek(flexInputFileStreamPosition + aFlex.vertOffset, SeekOrigin.Begin);
			int num = aFlex.vertCount - 1;
			for (int k = 0; k <= num; k++)
			{
				long eyeballInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlVertAnim aVertAnim = ((aFlex.vertAnimType != aFlex.STUDIO_VERT_ANIM_WRINKLE) ? new SourceMdlVertAnim() : new SourceMdlVertAnimWrinkle());
				aVertAnim.index = theInputFileReader.ReadUInt16();
				aVertAnim.speed = theInputFileReader.ReadByte();
				aVertAnim.side = theInputFileReader.ReadByte();
				int x = 0;
				do
				{
					aVertAnim.set_deltaUShort(x, theInputFileReader.ReadUInt16());
					x++;
				}
				while (x <= 2);
				int x2 = 0;
				do
				{
					aVertAnim.set_nDeltaUShort(x2, theInputFileReader.ReadUInt16());
					x2++;
				}
				while (x2 <= 2);
				if (aFlex.vertAnimType == aFlex.STUDIO_VERT_ANIM_WRINKLE)
				{
					((SourceMdlVertAnimWrinkle)aVertAnim).wrinkleDelta = theInputFileReader.ReadInt16();
				}
				aFlex.theVertAnims.Add(aVertAnim);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private int SortVertAnims(SourceMdlVertAnim x, SourceMdlVertAnim y)
	{
		return x.index.CompareTo(y.index);
	}

	public void ReadFlexDescs()
	{
		if (theMdlFileData.flexDescCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.flexDescOffset, SeekOrigin.Begin);
		theMdlFileData.theFlexDescs = new List<SourceMdlFlexDesc>();
		checked
		{
			int num = theMdlFileData.flexDescCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long flexDescInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlFlexDesc aFlexDesc = new SourceMdlFlexDesc();
				aFlexDesc.nameOffset = theInputFileReader.ReadInt32();
				theMdlFileData.theFlexDescs.Add(aFlexDesc);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aFlexDesc.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(flexDescInputFileStreamPosition + aFlexDesc.nameOffset, SeekOrigin.Begin);
					aFlexDesc.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					aFlexDesc.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadFlexControllers()
	{
		if (theMdlFileData.flexControllerCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.flexControllerOffset, SeekOrigin.Begin);
		theMdlFileData.theFlexControllers = new List<SourceMdlFlexController>();
		checked
		{
			int num = theMdlFileData.flexControllerCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long flexControllerInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlFlexController aFlexController = new SourceMdlFlexController();
				aFlexController.typeOffset = theInputFileReader.ReadInt32();
				aFlexController.nameOffset = theInputFileReader.ReadInt32();
				aFlexController.localToGlobal = theInputFileReader.ReadInt32();
				aFlexController.min = theInputFileReader.ReadSingle();
				aFlexController.max = theInputFileReader.ReadSingle();
				theMdlFileData.theFlexControllers.Add(aFlexController);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aFlexController.typeOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(flexControllerInputFileStreamPosition + aFlexController.typeOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aFlexController.theType = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aFlexController.theType = "";
				}
				if (aFlexController.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(flexControllerInputFileStreamPosition + aFlexController.nameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aFlexController.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
					List<string> cleanFlexControllerNames = new List<string>();
					int num2 = theMdlFileData.theFlexControllers.Count - 1;
					for (int flexControllerIndex = 0; flexControllerIndex <= num2; flexControllerIndex++)
					{
						aFlexController = theMdlFileData.theFlexControllers[flexControllerIndex];
						string newName = aFlexController.theName;
						newName = newName.Replace("-", "");
						int nameNumber = 1;
						while (cleanFlexControllerNames.Contains(newName))
						{
							nameNumber++;
							newName = aFlexController.theName + nameNumber;
						}
						cleanFlexControllerNames.Add(newName);
						aFlexController.theName = newName;
					}
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aFlexController.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadFlexRules()
	{
		if (theMdlFileData.flexRuleCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.flexRuleOffset, SeekOrigin.Begin);
		theMdlFileData.theFlexRules = new List<SourceMdlFlexRule>();
		checked
		{
			int num = theMdlFileData.flexRuleCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long flexRuleInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlFlexRule aFlexRule = new SourceMdlFlexRule();
				aFlexRule.flexIndex = theInputFileReader.ReadInt32();
				aFlexRule.opCount = theInputFileReader.ReadInt32();
				aFlexRule.opOffset = theInputFileReader.ReadInt32();
				theMdlFileData.theFlexRules.Add(aFlexRule);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				theMdlFileData.theFlexDescs[aFlexRule.flexIndex].theDescIsUsedByFlexRule = true;
				if (aFlexRule.opCount > 0 && aFlexRule.opOffset != 0)
				{
					ReadFlexOps(flexRuleInputFileStreamPosition, aFlexRule);
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadFlexOps(long flexRuleInputFileStreamPosition, SourceMdlFlexRule aFlexRule)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(flexRuleInputFileStreamPosition + aFlexRule.opOffset, SeekOrigin.Begin);
			aFlexRule.theFlexOps = new List<SourceMdlFlexOp>();
			int num = aFlexRule.opCount - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlFlexOp aFlexOp = new SourceMdlFlexOp();
				aFlexOp.op = theInputFileReader.ReadInt32();
				if (aFlexOp.op == 1)
				{
					aFlexOp.value = theInputFileReader.ReadSingle();
				}
				else
				{
					aFlexOp.index = theInputFileReader.ReadInt32();
					if (aFlexOp.op == 3)
					{
						theMdlFileData.theFlexDescs[aFlexOp.index].theDescIsUsedByFlexRule = true;
					}
				}
				aFlexRule.theFlexOps.Add(aFlexOp);
			}
		}
	}

	public void ReadIkChains()
	{
		if (theMdlFileData.ikChainCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.ikChainOffset, SeekOrigin.Begin);
		theMdlFileData.theIkChains = new List<SourceMdlIkChain>();
		checked
		{
			int num = theMdlFileData.ikChainCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long ikChainInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlIkChain anIkChain = new SourceMdlIkChain();
				anIkChain.nameOffset = theInputFileReader.ReadInt32();
				anIkChain.linkType = theInputFileReader.ReadInt32();
				anIkChain.linkCount = theInputFileReader.ReadInt32();
				anIkChain.linkOffset = theInputFileReader.ReadInt32();
				theMdlFileData.theIkChains.Add(anIkChain);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (anIkChain.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(ikChainInputFileStreamPosition + anIkChain.nameOffset, SeekOrigin.Begin);
					anIkChain.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					anIkChain.theName = "";
				}
				ReadIkLinks(ikChainInputFileStreamPosition, anIkChain);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadIkLinks(long ikChainInputFileStreamPosition, SourceMdlIkChain anIkChain)
	{
		checked
		{
			if (anIkChain.linkCount > 0)
			{
				theInputFileReader.BaseStream.Seek(ikChainInputFileStreamPosition + anIkChain.linkOffset, SeekOrigin.Begin);
				anIkChain.theLinks = new List<SourceMdlIkLink>();
				int num = anIkChain.linkCount - 1;
				for (int j = 0; j <= num; j++)
				{
					SourceMdlIkLink anIkLink = new SourceMdlIkLink();
					anIkLink.boneIndex = theInputFileReader.ReadInt32();
					anIkLink.idealBendingDirection.x = theInputFileReader.ReadSingle();
					anIkLink.idealBendingDirection.y = theInputFileReader.ReadSingle();
					anIkLink.idealBendingDirection.z = theInputFileReader.ReadSingle();
					anIkLink.unused0.x = theInputFileReader.ReadSingle();
					anIkLink.unused0.y = theInputFileReader.ReadSingle();
					anIkLink.unused0.z = theInputFileReader.ReadSingle();
					anIkChain.theLinks.Add(anIkLink);
				}
			}
		}
	}

	public void ReadIkLocks()
	{
		if (theMdlFileData.localIkAutoPlayLockCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.localIkAutoPlayLockOffset, SeekOrigin.Begin);
		theMdlFileData.theIkLocks = new List<SourceMdlIkLock>();
		checked
		{
			int num = theMdlFileData.localIkAutoPlayLockCount - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlIkLock anIkLock = new SourceMdlIkLock();
				anIkLock.chainIndex = theInputFileReader.ReadInt32();
				anIkLock.posWeight = theInputFileReader.ReadSingle();
				anIkLock.localQWeight = theInputFileReader.ReadSingle();
				anIkLock.flags = theInputFileReader.ReadInt32();
				int num2 = anIkLock.unused.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					anIkLock.unused[x] = theInputFileReader.ReadInt32();
				}
				theMdlFileData.theIkLocks.Add(anIkLock);
			}
		}
	}

	public void ReadMouths()
	{
		checked
		{
			if (theMdlFileData.mouthCount > 0)
			{
				theInputFileReader.BaseStream.Seek(theMdlFileData.mouthOffset, SeekOrigin.Begin);
				theMdlFileData.theMouths = new List<SourceMdlMouth>();
				int num = theMdlFileData.mouthCount - 1;
				for (int i = 0; i <= num; i++)
				{
					SourceMdlMouth aMouth = new SourceMdlMouth();
					aMouth.boneIndex = theInputFileReader.ReadInt32();
					aMouth.forward.x = theInputFileReader.ReadSingle();
					aMouth.forward.y = theInputFileReader.ReadSingle();
					aMouth.forward.z = theInputFileReader.ReadSingle();
					aMouth.flexDescIndex = theInputFileReader.ReadInt32();
					theMdlFileData.theMouths.Add(aMouth);
				}
				if (theMdlFileData.theMouths.Count > 0)
				{
					theMdlFileData.theBodyParts[0].theModelCommandIsUsed = true;
				}
			}
		}
	}

	public void ReadPoseParamDescs()
	{
		if (theMdlFileData.localPoseParamaterCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.localPoseParameterOffset, SeekOrigin.Begin);
		theMdlFileData.thePoseParamDescs = new List<SourceMdlPoseParamDesc>();
		checked
		{
			int num = theMdlFileData.localPoseParamaterCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long poseInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlPoseParamDesc aPoseParamDesc = new SourceMdlPoseParamDesc();
				aPoseParamDesc.nameOffset = theInputFileReader.ReadInt32();
				aPoseParamDesc.flags = theInputFileReader.ReadInt32();
				aPoseParamDesc.startingValue = theInputFileReader.ReadSingle();
				aPoseParamDesc.endingValue = theInputFileReader.ReadSingle();
				aPoseParamDesc.loopingRange = theInputFileReader.ReadSingle();
				theMdlFileData.thePoseParamDescs.Add(aPoseParamDesc);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aPoseParamDesc.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(poseInputFileStreamPosition + aPoseParamDesc.nameOffset, SeekOrigin.Begin);
					aPoseParamDesc.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					aPoseParamDesc.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadTextures()
	{
		if (theMdlFileData.textureCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.textureOffset, SeekOrigin.Begin);
		theMdlFileData.theTextures = new List<SourceMdlTexture>();
		checked
		{
			int num = theMdlFileData.textureCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long textureInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlTexture aTexture = new SourceMdlTexture();
				aTexture.nameOffset = theInputFileReader.ReadInt32();
				aTexture.flags = theInputFileReader.ReadInt32();
				aTexture.used = theInputFileReader.ReadInt32();
				aTexture.unused1 = theInputFileReader.ReadInt32();
				aTexture.materialP = theInputFileReader.ReadInt32();
				aTexture.clientMaterialP = theInputFileReader.ReadInt32();
				int x = 0;
				do
				{
					aTexture.unused[x] = theInputFileReader.ReadInt32();
					x++;
				}
				while (x <= 9);
				theMdlFileData.theTextures.Add(aTexture);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aTexture.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(textureInputFileStreamPosition + aTexture.nameOffset, SeekOrigin.Begin);
					aTexture.thePathFileName = FileManager.ReadNullTerminatedString(theInputFileReader);
					aTexture.thePathFileName = FileManager.GetNormalizedPathFileName(aTexture.thePathFileName);
				}
				else
				{
					aTexture.thePathFileName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadTexturePaths()
	{
		if (theMdlFileData.texturePathCount <= 0)
		{
			return;
		}
		checked
		{
			long fileOffsetStart = default;
			{
				theInputFileReader.BaseStream.Seek(theMdlFileData.texturePathOffset, SeekOrigin.Begin);
				fileOffsetStart = theInputFileReader.BaseStream.Position;
				theMdlFileData.theTexturePaths = new List<string>();
				int num = theMdlFileData.texturePathCount - 1;
				for (int i = 0; i <= num; i++)
				{
					long texturePathInputFileStreamPosition = theInputFileReader.BaseStream.Position;
					int texturePathOffset = theInputFileReader.ReadInt32();
					long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
					string aTexturePath;
					if (texturePathOffset != 0)
					{
						theInputFileReader.BaseStream.Seek(texturePathOffset, SeekOrigin.Begin);
						aTexturePath = FileManager.ReadNullTerminatedString(theInputFileReader);
						aTexturePath = FileManager.GetNormalizedPathFileName(aTexturePath);
					}
					else
					{
						aTexturePath = "";
					}
					theMdlFileData.theTexturePaths.Add(aTexturePath);
					theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
				}
			}
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadSkinFamilies()
	{
		if (theMdlFileData.skinFamilyCount <= 0 || theMdlFileData.skinReferenceCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.skinFamilyOffset, SeekOrigin.Begin);
		theMdlFileData.theSkinFamilies = new List<List<short>>();
		checked
		{
			int num = theMdlFileData.skinFamilyCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long skinFamilyInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				List<short> aSkinFamily = new List<short>();
				int num2 = theMdlFileData.skinReferenceCount - 1;
				for (int j = 0; j <= num2; j++)
				{
					short aSkinRef = theInputFileReader.ReadInt16();
					aSkinFamily.Add(aSkinRef);
				}
				theMdlFileData.theSkinFamilies.Add(aSkinFamily);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	public void ReadModelGroups()
	{
		if (theMdlFileData.includeModelCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.includeModelOffset, SeekOrigin.Begin);
		theMdlFileData.theModelGroups = new List<SourceMdlModelGroup>();
		checked
		{
			int num = theMdlFileData.includeModelCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long includeModelInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlModelGroup aModelGroup = new SourceMdlModelGroup();
				aModelGroup.labelOffset = theInputFileReader.ReadInt32();
				aModelGroup.fileNameOffset = theInputFileReader.ReadInt32();
				theMdlFileData.theModelGroups.Add(aModelGroup);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aModelGroup.labelOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(includeModelInputFileStreamPosition + aModelGroup.labelOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aModelGroup.theLabel = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aModelGroup.theLabel = "";
				}
				if (aModelGroup.fileNameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(includeModelInputFileStreamPosition + aModelGroup.fileNameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aModelGroup.theFileName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aModelGroup.theFileName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadFlexControllerUis()
	{
		if (theMdlFileData.flexControllerUiCount <= 0 || theMdlFileData.flexControllerUiOffset == 1279345491)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.flexControllerUiOffset, SeekOrigin.Begin);
		theMdlFileData.theFlexControllerUis = new List<SourceMdlFlexControllerUi>();
		checked
		{
			int num = theMdlFileData.flexControllerUiCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long flexControllerUiInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlFlexControllerUi aFlexControllerUi = new SourceMdlFlexControllerUi();
				aFlexControllerUi.nameOffset = theInputFileReader.ReadInt32();
				aFlexControllerUi.config0 = theInputFileReader.ReadInt32();
				aFlexControllerUi.config1 = theInputFileReader.ReadInt32();
				aFlexControllerUi.config2 = theInputFileReader.ReadInt32();
				aFlexControllerUi.remapType = theInputFileReader.ReadByte();
				aFlexControllerUi.controlIsStereo = theInputFileReader.ReadByte();
				int num2 = aFlexControllerUi.unused.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aFlexControllerUi.unused[x] = theInputFileReader.ReadByte();
				}
				theMdlFileData.theFlexControllerUis.Add(aFlexControllerUi);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aFlexControllerUi.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(flexControllerUiInputFileStreamPosition + aFlexControllerUi.nameOffset, SeekOrigin.Begin);
					aFlexControllerUi.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					aFlexControllerUi.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadKeyValues()
	{
		checked
		{
			if (theMdlFileData.keyValueSize > 0)
			{
				theInputFileReader.BaseStream.Seek(theMdlFileData.keyValueOffset, SeekOrigin.Begin);
				theMdlFileData.theKeyValuesText = FileManager.ReadText(theInputFileReader, theMdlFileData.keyValueSize - 1);
				char nullChar = theInputFileReader.ReadChar();
				long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
				FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
			}
		}
	}

	public void ReadBoneTransforms()
	{
		if (theMdlFileData.sourceBoneTransformCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.sourceBoneTransformOffset, SeekOrigin.Begin);
		theMdlFileData.theBoneTransforms = new List<SourceMdlBoneTransform>();
		checked
		{
			int num = theMdlFileData.sourceBoneTransformCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long boneInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlBoneTransform aBoneTransform = new SourceMdlBoneTransform();
				aBoneTransform.nameOffset = theInputFileReader.ReadInt32();
				aBoneTransform.preTransformColumn0 = new SourceVector();
				aBoneTransform.preTransformColumn1 = new SourceVector();
				aBoneTransform.preTransformColumn2 = new SourceVector();
				aBoneTransform.preTransformColumn3 = new SourceVector();
				aBoneTransform.preTransformColumn0.x = theInputFileReader.ReadSingle();
				aBoneTransform.preTransformColumn1.x = theInputFileReader.ReadSingle();
				aBoneTransform.preTransformColumn2.x = theInputFileReader.ReadSingle();
				aBoneTransform.preTransformColumn3.x = theInputFileReader.ReadSingle();
				aBoneTransform.preTransformColumn0.y = theInputFileReader.ReadSingle();
				aBoneTransform.preTransformColumn1.y = theInputFileReader.ReadSingle();
				aBoneTransform.preTransformColumn2.y = theInputFileReader.ReadSingle();
				aBoneTransform.preTransformColumn3.y = theInputFileReader.ReadSingle();
				aBoneTransform.preTransformColumn0.z = theInputFileReader.ReadSingle();
				aBoneTransform.preTransformColumn1.z = theInputFileReader.ReadSingle();
				aBoneTransform.preTransformColumn2.z = theInputFileReader.ReadSingle();
				aBoneTransform.preTransformColumn3.z = theInputFileReader.ReadSingle();
				aBoneTransform.postTransformColumn0 = new SourceVector();
				aBoneTransform.postTransformColumn1 = new SourceVector();
				aBoneTransform.postTransformColumn2 = new SourceVector();
				aBoneTransform.postTransformColumn3 = new SourceVector();
				aBoneTransform.postTransformColumn0.x = theInputFileReader.ReadSingle();
				aBoneTransform.postTransformColumn1.x = theInputFileReader.ReadSingle();
				aBoneTransform.postTransformColumn2.x = theInputFileReader.ReadSingle();
				aBoneTransform.postTransformColumn3.x = theInputFileReader.ReadSingle();
				aBoneTransform.postTransformColumn0.y = theInputFileReader.ReadSingle();
				aBoneTransform.postTransformColumn1.y = theInputFileReader.ReadSingle();
				aBoneTransform.postTransformColumn2.y = theInputFileReader.ReadSingle();
				aBoneTransform.postTransformColumn3.y = theInputFileReader.ReadSingle();
				aBoneTransform.postTransformColumn0.z = theInputFileReader.ReadSingle();
				aBoneTransform.postTransformColumn1.z = theInputFileReader.ReadSingle();
				aBoneTransform.postTransformColumn2.z = theInputFileReader.ReadSingle();
				aBoneTransform.postTransformColumn3.z = theInputFileReader.ReadSingle();
				theMdlFileData.theBoneTransforms.Add(aBoneTransform);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aBoneTransform.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(boneInputFileStreamPosition + aBoneTransform.nameOffset, SeekOrigin.Begin);
					aBoneTransform.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else if (aBoneTransform.theName == null)
				{
					aBoneTransform.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadLinearBoneTable()
	{
		if (theMdlFileData.linearBoneOffset <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.studioHeader2Offset + theMdlFileData.linearBoneOffset, SeekOrigin.Begin);
			long boneTableInputFileStreamPosition = theInputFileReader.BaseStream.Position;
			theMdlFileData.theLinearBoneTable = new SourceMdlLinearBone();
			SourceMdlLinearBone linearBoneTable = theMdlFileData.theLinearBoneTable;
			linearBoneTable.boneCount = theInputFileReader.ReadInt32();
			linearBoneTable.flagsOffset = theInputFileReader.ReadInt32();
			linearBoneTable.parentOffset = theInputFileReader.ReadInt32();
			linearBoneTable.posOffset = theInputFileReader.ReadInt32();
			linearBoneTable.quatOffset = theInputFileReader.ReadInt32();
			linearBoneTable.rotOffset = theInputFileReader.ReadInt32();
			linearBoneTable.poseToBoneOffset = theInputFileReader.ReadInt32();
			linearBoneTable.posScaleOffset = theInputFileReader.ReadInt32();
			linearBoneTable.rotScaleOffset = theInputFileReader.ReadInt32();
			linearBoneTable.qAlignmentOffset = theInputFileReader.ReadInt32();
			int num = linearBoneTable.unused.Length - 1;
			for (int x = 0; x <= num; x++)
			{
				linearBoneTable.unused[x] = theInputFileReader.ReadInt32();
			}
			theInputFileReader.BaseStream.Seek(boneTableInputFileStreamPosition + linearBoneTable.flagsOffset, SeekOrigin.Begin);
			long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
			int num2 = linearBoneTable.boneCount - 1;
			for (int i = 0; i <= num2; i++)
			{
				int flags = theInputFileReader.ReadInt32();
				linearBoneTable.theFlags.Add(flags);
			}
			long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd2, 4);
			theInputFileReader.BaseStream.Seek(boneTableInputFileStreamPosition + linearBoneTable.parentOffset, SeekOrigin.Begin);
			fileOffsetStart2 = theInputFileReader.BaseStream.Position;
			int num3 = linearBoneTable.boneCount - 1;
			for (int j = 0; j <= num3; j++)
			{
				int parent = theInputFileReader.ReadInt32();
				linearBoneTable.theParents.Add(parent);
			}
			fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd2, 4);
			theInputFileReader.BaseStream.Seek(boneTableInputFileStreamPosition + linearBoneTable.posOffset, SeekOrigin.Begin);
			fileOffsetStart2 = theInputFileReader.BaseStream.Position;
			int num4 = linearBoneTable.boneCount - 1;
			for (int k = 0; k <= num4; k++)
			{
				SourceVector position = new SourceVector();
				position.x = theInputFileReader.ReadSingle();
				position.y = theInputFileReader.ReadSingle();
				position.z = theInputFileReader.ReadSingle();
				linearBoneTable.thePositions.Add(position);
			}
			fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd2, 4);
			theInputFileReader.BaseStream.Seek(boneTableInputFileStreamPosition + linearBoneTable.quatOffset, SeekOrigin.Begin);
			fileOffsetStart2 = theInputFileReader.BaseStream.Position;
			int num5 = linearBoneTable.boneCount - 1;
			for (int l = 0; l <= num5; l++)
			{
				SourceQuaternion quaternion = new SourceQuaternion();
				quaternion.x = theInputFileReader.ReadSingle();
				quaternion.y = theInputFileReader.ReadSingle();
				quaternion.z = theInputFileReader.ReadSingle();
				quaternion.w = theInputFileReader.ReadSingle();
				linearBoneTable.theQuaternions.Add(quaternion);
			}
			fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd2, 4);
			theInputFileReader.BaseStream.Seek(boneTableInputFileStreamPosition + linearBoneTable.rotOffset, SeekOrigin.Begin);
			fileOffsetStart2 = theInputFileReader.BaseStream.Position;
			int num6 = linearBoneTable.boneCount - 1;
			for (int m = 0; m <= num6; m++)
			{
				SourceVector rotation = new SourceVector();
				rotation.x = theInputFileReader.ReadSingle();
				rotation.y = theInputFileReader.ReadSingle();
				rotation.z = theInputFileReader.ReadSingle();
				linearBoneTable.theRotations.Add(rotation);
			}
			fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd2, 4);
			theInputFileReader.BaseStream.Seek(boneTableInputFileStreamPosition + linearBoneTable.poseToBoneOffset, SeekOrigin.Begin);
			fileOffsetStart2 = theInputFileReader.BaseStream.Position;
			int num7 = linearBoneTable.boneCount - 1;
			for (int n = 0; n <= num7; n++)
			{
				SourceVector poseToBoneDataColumn0 = new SourceVector();
				SourceVector poseToBoneDataColumn1 = new SourceVector();
				SourceVector poseToBoneDataColumn2 = new SourceVector();
				SourceVector poseToBoneDataColumn3 = new SourceVector();
				poseToBoneDataColumn0.x = theInputFileReader.ReadSingle();
				poseToBoneDataColumn1.x = theInputFileReader.ReadSingle();
				poseToBoneDataColumn2.x = theInputFileReader.ReadSingle();
				poseToBoneDataColumn3.x = theInputFileReader.ReadSingle();
				poseToBoneDataColumn0.y = theInputFileReader.ReadSingle();
				poseToBoneDataColumn1.y = theInputFileReader.ReadSingle();
				poseToBoneDataColumn2.y = theInputFileReader.ReadSingle();
				poseToBoneDataColumn3.y = theInputFileReader.ReadSingle();
				poseToBoneDataColumn0.z = theInputFileReader.ReadSingle();
				poseToBoneDataColumn1.z = theInputFileReader.ReadSingle();
				poseToBoneDataColumn2.z = theInputFileReader.ReadSingle();
				poseToBoneDataColumn3.z = theInputFileReader.ReadSingle();
				linearBoneTable.thePoseToBoneDataColumn0s.Add(poseToBoneDataColumn0);
				linearBoneTable.thePoseToBoneDataColumn1s.Add(poseToBoneDataColumn1);
				linearBoneTable.thePoseToBoneDataColumn2s.Add(poseToBoneDataColumn2);
				linearBoneTable.thePoseToBoneDataColumn3s.Add(poseToBoneDataColumn3);
			}
			fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd2, 4);
			theInputFileReader.BaseStream.Seek(boneTableInputFileStreamPosition + linearBoneTable.posScaleOffset, SeekOrigin.Begin);
			fileOffsetStart2 = theInputFileReader.BaseStream.Position;
			int num8 = linearBoneTable.boneCount - 1;
			for (int num9 = 0; num9 <= num8; num9++)
			{
				SourceVector positionScale = new SourceVector();
				positionScale.x = theInputFileReader.ReadSingle();
				positionScale.y = theInputFileReader.ReadSingle();
				positionScale.z = theInputFileReader.ReadSingle();
				linearBoneTable.thePositionScales.Add(positionScale);
			}
			fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd2, 4);
			theInputFileReader.BaseStream.Seek(boneTableInputFileStreamPosition + linearBoneTable.rotScaleOffset, SeekOrigin.Begin);
			fileOffsetStart2 = theInputFileReader.BaseStream.Position;
			int num10 = linearBoneTable.boneCount - 1;
			for (int num11 = 0; num11 <= num10; num11++)
			{
				SourceVector rotationScale = new SourceVector();
				rotationScale.x = theInputFileReader.ReadSingle();
				rotationScale.y = theInputFileReader.ReadSingle();
				rotationScale.z = theInputFileReader.ReadSingle();
				linearBoneTable.theRotationScales.Add(rotationScale);
			}
			fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd2, 4);
			theInputFileReader.BaseStream.Seek(boneTableInputFileStreamPosition + linearBoneTable.qAlignmentOffset, SeekOrigin.Begin);
			fileOffsetStart2 = theInputFileReader.BaseStream.Position;
			int num12 = linearBoneTable.boneCount - 1;
			for (int num13 = 0; num13 <= num12; num13++)
			{
				SourceQuaternion qAlignment = new SourceQuaternion();
				qAlignment.x = theInputFileReader.ReadSingle();
				qAlignment.y = theInputFileReader.ReadSingle();
				qAlignment.z = theInputFileReader.ReadSingle();
				qAlignment.w = theInputFileReader.ReadSingle();
				linearBoneTable.theQAlignments.Add(qAlignment);
			}
			fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd2, 4);
		}
	}

	public void ReadBodygroupPresets()
	{
		if (theMdlFileData.bodygroupPresetCount <= 0 || theMdlFileData.bodygroupPresetOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.bodygroupPresetOffset, SeekOrigin.Begin);
			theMdlFileData.theBodygroupPresets = new List<SourceMdlBodygroupPreset>();
			int num = theMdlFileData.bodygroupPresetCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long bodygroupPresetInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlBodygroupPreset aBodygroupPreset = new SourceMdlBodygroupPreset();
				aBodygroupPreset.nameOffset = theInputFileReader.ReadInt32();
				aBodygroupPreset.value = theInputFileReader.ReadInt32();
				aBodygroupPreset.mask = theInputFileReader.ReadInt32();
				theMdlFileData.theBodygroupPresets.Add(aBodygroupPreset);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aBodygroupPreset.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(bodygroupPresetInputFileStreamPosition + aBodygroupPreset.nameOffset, SeekOrigin.Begin);
					aBodygroupPreset.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else if (aBodygroupPreset.theName == null)
				{
					aBodygroupPreset.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void PostProcess()
	{
		if (theMdlFileData.theBodyParts == null)
		{
			return;
		}
		foreach (SourceMdlBodyPart aBodyPart in theMdlFileData.theBodyParts)
		{
			foreach (SourceMdlModel aBodyModel in aBodyPart.theModels)
			{
				if (aBodyModel.theEyeballs != null && aBodyModel.theEyeballs.Count > 0)
				{
					aBodyPart.theModelCommandIsUsed = true;
					aBodyPart.theEyeballOptionIsUsed = true;
					break;
				}
				if (aBodyModel.theMeshes == null)
				{
					continue;
				}
				foreach (SourceMdlMesh aMesh in aBodyModel.theMeshes)
				{
					if (aMesh.theFlexes != null && aMesh.theFlexes.Count > 0)
					{
						aBodyPart.theModelCommandIsUsed = true;
						break;
					}
				}
				if (aBodyPart.theModelCommandIsUsed)
				{
					break;
				}
			}
		}
	}

	public void CreateFlexFrameList()
	{
		if (theMdlFileData.theFlexDescs == null || theMdlFileData.theFlexDescs.Count <= 0)
		{
			return;
		}
		int cumulativebodyPartVertexIndexStart = 0;
		checked
		{
			int num = theMdlFileData.theBodyParts.Count - 1;
			for (int bodyPartIndex = 0; bodyPartIndex <= num; bodyPartIndex++)
			{
				SourceMdlBodyPart aBodyPart = theMdlFileData.theBodyParts[bodyPartIndex];
				List<List<FlexFrame>> flexDescToFlexFrames = new List<List<FlexFrame>>();
				int num2 = theMdlFileData.theFlexDescs.Count - 1;
				for (int x = 0; x <= num2; x++)
				{
					List<FlexFrame> flexFrameList = new List<FlexFrame>();
					flexDescToFlexFrames.Add(flexFrameList);
				}
				aBodyPart.theFlexFrames = new List<FlexFrame>();
				FlexFrame aFlexFrame = new FlexFrame();
				aBodyPart.theFlexFrames.Add(aFlexFrame);
				if (aBodyPart.theModels == null || aBodyPart.theModels.Count <= 0)
				{
					continue;
				}
				int num3 = aBodyPart.theModels.Count - 1;
				for (int modelIndex = 0; modelIndex <= num3; modelIndex++)
				{
					SourceMdlModel aModel = aBodyPart.theModels[modelIndex];
					if (aModel.theMeshes != null && aModel.theMeshes.Count > 0)
					{
						int num4 = aModel.theMeshes.Count - 1;
						for (int meshIndex = 0; meshIndex <= num4; meshIndex++)
						{
							SourceMdlMesh aMesh = aModel.theMeshes[meshIndex];
							int meshVertexIndexStart = theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex].theMeshes[meshIndex].vertexIndexStart;
							if (aMesh.theFlexes == null || aMesh.theFlexes.Count <= 0)
							{
								continue;
							}
							int num5 = aMesh.theFlexes.Count - 1;
							for (int flexIndex = 0; flexIndex <= num5; flexIndex++)
							{
								SourceMdlFlex aFlex = aMesh.theFlexes[flexIndex];
								aFlexFrame = null;
								if (flexDescToFlexFrames[aFlex.flexDescIndex] != null)
								{
									int num6 = flexDescToFlexFrames[aFlex.flexDescIndex].Count - 1;
									for (int i = 0; i <= num6; i++)
									{
										FlexFrame searchedFlexFrame = flexDescToFlexFrames[aFlex.flexDescIndex][i];
										if (searchedFlexFrame.flexes[0].target0 == aFlex.target0 && searchedFlexFrame.flexes[0].target1 == aFlex.target1 && searchedFlexFrame.flexes[0].target2 == aFlex.target2 && searchedFlexFrame.flexes[0].target3 == aFlex.target3)
										{
											aFlexFrame = searchedFlexFrame;
											break;
										}
									}
								}
								if (aFlexFrame == null)
								{
									aFlexFrame = new FlexFrame();
									aBodyPart.theFlexFrames.Add(aFlexFrame);
									aFlexFrame.bodyAndMeshVertexIndexStarts = new List<int>();
									aFlexFrame.flexes = new List<SourceMdlFlex>();
									int aFlexDescPartnerIndex = aMesh.theFlexes[flexIndex].flexDescPartnerIndex;
									aFlexFrame.flexName = theMdlFileData.theFlexDescs[aFlex.flexDescIndex].theName;
									if (aFlexDescPartnerIndex > 0)
									{
										aFlexFrame.flexDescription = aFlexFrame.flexName;
										aFlexFrame.flexDescription += "+";
										aFlexFrame.flexDescription += theMdlFileData.theFlexDescs[aFlex.flexDescPartnerIndex].theName;
										aFlexFrame.flexHasPartner = true;
										aFlexFrame.flexPartnerName = theMdlFileData.theFlexDescs[aFlex.flexDescPartnerIndex].theName;
										aFlexFrame.flexSplit = GetSplit(aFlex, meshVertexIndexStart);
										theMdlFileData.theFlexDescs[aFlex.flexDescPartnerIndex].theDescIsUsedByFlex = true;
									}
									else
									{
										aFlexFrame.flexDescription = aFlexFrame.flexName;
										aFlexFrame.flexHasPartner = false;
									}
									theMdlFileData.theFlexDescs[aFlex.flexDescIndex].theDescIsUsedByFlex = true;
									flexDescToFlexFrames[aFlex.flexDescIndex].Add(aFlexFrame);
								}
								aFlexFrame.bodyAndMeshVertexIndexStarts.Add(meshVertexIndexStart + cumulativebodyPartVertexIndexStart);
								aFlexFrame.flexes.Add(aFlex);
							}
						}
					}
					cumulativebodyPartVertexIndexStart += aModel.vertexCount;
				}
			}
		}
	}

	private int FindFlexFrameIndex(List<FlexFrame> flexFrames, string flexName, int eyelidPartIndex)
	{
		int eyelidFlexCount = 0;
		checked
		{
			int num = flexFrames.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				if (Operators.CompareString(flexName, flexFrames[i].flexName, TextCompare: false) == 0)
				{
					if (eyelidFlexCount == eyelidPartIndex)
					{
						return i;
					}
					eyelidFlexCount++;
				}
			}
			return 0;
		}
	}

	private double GetSplit(SourceMdlFlex aFlex, int meshVertexIndexStart)
	{
		return 1.0;
	}
}

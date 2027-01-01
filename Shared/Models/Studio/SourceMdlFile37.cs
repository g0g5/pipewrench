#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlFile37
{
	protected BinaryReader theInputFileReader;

	protected SourceMdlFileData37 theMdlFileData;

	public SourceMdlFile37(BinaryReader mdlFileReader, SourceMdlFileData37 mdlFileData)
	{
		theInputFileReader = mdlFileReader;
		theMdlFileData = mdlFileData;
	}

	public void ReadMdlHeader00(string logDescription)
	{
		theMdlFileData.id = theInputFileReader.ReadChars(4);
		theMdlFileData.theID = new string(theMdlFileData.id);
		theMdlFileData.version = theInputFileReader.ReadInt32();
		theMdlFileData.checksum = theInputFileReader.ReadInt32();
		theMdlFileData.name = theInputFileReader.ReadChars(theMdlFileData.name.Length);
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
		theMdlFileData.animationCount = theInputFileReader.ReadInt32();
		theMdlFileData.animationOffset = theInputFileReader.ReadInt32();
		theMdlFileData.animationGroupCount = theInputFileReader.ReadInt32();
		theMdlFileData.animationGroupOffset = theInputFileReader.ReadInt32();
		theMdlFileData.boneDescCount = theInputFileReader.ReadInt32();
		theMdlFileData.boneDescOffset = theInputFileReader.ReadInt32();
		theMdlFileData.localSequenceCount = theInputFileReader.ReadInt32();
		theMdlFileData.localSequenceOffset = theInputFileReader.ReadInt32();
		theMdlFileData.sequencesIndexedFlag = theInputFileReader.ReadInt32();
		theMdlFileData.sequenceGroupCount = theInputFileReader.ReadInt32();
		theMdlFileData.sequenceGroupOffset = theInputFileReader.ReadInt32();
		theMdlFileData.textureCount = theInputFileReader.ReadInt32();
		theMdlFileData.textureOffset = theInputFileReader.ReadInt32();
		theMdlFileData.texturePathCount = theInputFileReader.ReadInt32();
		theMdlFileData.texturePathOffset = theInputFileReader.ReadInt32();
		theMdlFileData.skinReferenceCount = theInputFileReader.ReadInt32();
		theMdlFileData.skinFamilyCount = theInputFileReader.ReadInt32();
		theMdlFileData.skinOffset = theInputFileReader.ReadInt32();
		theMdlFileData.bodyPartCount = theInputFileReader.ReadInt32();
		theMdlFileData.bodyPartOffset = theInputFileReader.ReadInt32();
		theMdlFileData.localAttachmentCount = theInputFileReader.ReadInt32();
		theMdlFileData.localAttachmentOffset = theInputFileReader.ReadInt32();
		theMdlFileData.transitionCount = theInputFileReader.ReadInt32();
		theMdlFileData.transitionOffset = theInputFileReader.ReadInt32();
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
				theMdlFileData.theSurfacePropName = FileManager.ReadNullTerminatedString(theInputFileReader);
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
			int num = theMdlFileData.unused.Length - 1;
			for (int x = 0; x <= num; x++)
			{
				theMdlFileData.unused[x] = theInputFileReader.ReadInt32();
			}
			if (theMdlFileData.bodyPartCount == 0 && theMdlFileData.localSequenceCount > 0)
			{
				theMdlFileData.theMdlFileOnlyHasAnimations = true;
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
			theMdlFileData.theBones = new List<SourceMdlBone37>();
			int num = theMdlFileData.boneCount - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				long boneInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlBone37 aBone = new SourceMdlBone37();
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
				aBone.quat = new SourceQuaternion();
				aBone.quat.x = theInputFileReader.ReadSingle();
				aBone.quat.y = theInputFileReader.ReadSingle();
				aBone.quat.z = theInputFileReader.ReadSingle();
				aBone.quat.w = theInputFileReader.ReadSingle();
				aBone.contents = theInputFileReader.ReadInt32();
				int num3 = aBone.unused.Length - 1;
				for (int x = 0; x <= num3; x++)
				{
					aBone.unused[x] = theInputFileReader.ReadInt32();
				}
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
				theMdlFileData.theBoneNameToBoneIndexMap.Add(aBone.theName, boneIndex);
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
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadBoneControllers()
	{
		if (theMdlFileData.boneControllerCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.boneControllerOffset, SeekOrigin.Begin);
			theMdlFileData.theBoneControllers = new List<SourceMdlBoneController37>();
			int num = theMdlFileData.boneControllerCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long boneControllerInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlBoneController37 aBoneController = new SourceMdlBoneController37();
				aBoneController.boneIndex = theInputFileReader.ReadInt32();
				aBoneController.type = theInputFileReader.ReadInt32();
				aBoneController.startBlah = theInputFileReader.ReadSingle();
				aBoneController.endBlah = theInputFileReader.ReadSingle();
				aBoneController.restIndex = theInputFileReader.ReadInt32();
				aBoneController.inputField = theInputFileReader.ReadInt32();
				int num2 = aBoneController.unused.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aBoneController.unused[x] = theInputFileReader.ReadByte();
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
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.localAttachmentOffset, SeekOrigin.Begin);
			theMdlFileData.theAttachments = new List<SourceMdlAttachment37>();
			int num = theMdlFileData.localAttachmentCount - 1;
			long fileOffsetEnd = default;
			for (int i = 0; i <= num; i++)
			{
				long attachmentInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlAttachment37 anAttachment = new SourceMdlAttachment37();
				anAttachment.nameOffset = theInputFileReader.ReadInt32();
				anAttachment.type = theInputFileReader.ReadInt32();
				anAttachment.boneIndex = theInputFileReader.ReadInt32();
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
				theMdlFileData.theAttachments.Add(anAttachment);
				fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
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
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	public void ReadHitboxSets()
	{
		if (theMdlFileData.hitboxSetCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.hitboxSetOffset, SeekOrigin.Begin);
			theMdlFileData.theHitboxSets = new List<SourceMdlHitboxSet37>();
			int num = theMdlFileData.hitboxSetCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long hitboxSetInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlHitboxSet37 aHitboxSet = new SourceMdlHitboxSet37();
				aHitboxSet.nameOffset = theInputFileReader.ReadInt32();
				aHitboxSet.hitboxCount = theInputFileReader.ReadInt32();
				aHitboxSet.hitboxOffset = theInputFileReader.ReadInt32();
				theMdlFileData.theHitboxSets.Add(aHitboxSet);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aHitboxSet.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(hitboxSetInputFileStreamPosition + aHitboxSet.nameOffset, SeekOrigin.Begin);
					aHitboxSet.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					aHitboxSet.theName = "";
				}
				ReadHitboxes(hitboxSetInputFileStreamPosition, aHitboxSet);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadBoneDescs()
	{
		if (theMdlFileData.boneDescCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.boneDescOffset, SeekOrigin.Begin);
			theMdlFileData.theBoneDescs = new List<SourceMdlBoneDesc37>();
			int num = theMdlFileData.boneCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long boneDescInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlBoneDesc37 aBoneDesc = new SourceMdlBoneDesc37();
				aBoneDesc.nameOffset = theInputFileReader.ReadInt32();
				aBoneDesc.parentBoneIndex = theInputFileReader.ReadInt32();
				aBoneDesc.position = new SourceVector();
				aBoneDesc.position.x = theInputFileReader.ReadSingle();
				aBoneDesc.position.y = theInputFileReader.ReadSingle();
				aBoneDesc.position.z = theInputFileReader.ReadSingle();
				aBoneDesc.rotation = new SourceVector();
				aBoneDesc.rotation.x = theInputFileReader.ReadSingle();
				aBoneDesc.rotation.y = theInputFileReader.ReadSingle();
				aBoneDesc.rotation.z = theInputFileReader.ReadSingle();
				aBoneDesc.positionScale = new SourceVector();
				aBoneDesc.positionScale.x = theInputFileReader.ReadSingle();
				aBoneDesc.positionScale.y = theInputFileReader.ReadSingle();
				aBoneDesc.positionScale.z = theInputFileReader.ReadSingle();
				aBoneDesc.rotationScale = new SourceVector();
				aBoneDesc.rotationScale.x = theInputFileReader.ReadSingle();
				aBoneDesc.rotationScale.y = theInputFileReader.ReadSingle();
				aBoneDesc.rotationScale.z = theInputFileReader.ReadSingle();
				aBoneDesc.poseToBoneColumn0 = new SourceVector();
				aBoneDesc.poseToBoneColumn1 = new SourceVector();
				aBoneDesc.poseToBoneColumn2 = new SourceVector();
				aBoneDesc.poseToBoneColumn3 = new SourceVector();
				aBoneDesc.poseToBoneColumn0.x = theInputFileReader.ReadSingle();
				aBoneDesc.poseToBoneColumn1.x = theInputFileReader.ReadSingle();
				aBoneDesc.poseToBoneColumn2.x = theInputFileReader.ReadSingle();
				aBoneDesc.poseToBoneColumn3.x = theInputFileReader.ReadSingle();
				aBoneDesc.poseToBoneColumn0.y = theInputFileReader.ReadSingle();
				aBoneDesc.poseToBoneColumn1.y = theInputFileReader.ReadSingle();
				aBoneDesc.poseToBoneColumn2.y = theInputFileReader.ReadSingle();
				aBoneDesc.poseToBoneColumn3.y = theInputFileReader.ReadSingle();
				aBoneDesc.poseToBoneColumn0.z = theInputFileReader.ReadSingle();
				aBoneDesc.poseToBoneColumn1.z = theInputFileReader.ReadSingle();
				aBoneDesc.poseToBoneColumn2.z = theInputFileReader.ReadSingle();
				aBoneDesc.poseToBoneColumn3.z = theInputFileReader.ReadSingle();
				int num2 = aBoneDesc.unused.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aBoneDesc.unused[x] = theInputFileReader.ReadInt32();
				}
				theMdlFileData.theBoneDescs.Add(aBoneDesc);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aBoneDesc.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(boneDescInputFileStreamPosition + aBoneDesc.nameOffset, SeekOrigin.Begin);
					aBoneDesc.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else if (aBoneDesc.theName == null)
				{
					aBoneDesc.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadAnimGroups()
	{
		if (theMdlFileData.animationGroupCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.animationGroupOffset, SeekOrigin.Begin);
			theMdlFileData.theAnimGroups = new List<SourceMdlAnimGroup37>();
			int num = theMdlFileData.animationGroupCount - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlAnimGroup37 anAnimGroup = new SourceMdlAnimGroup37();
				anAnimGroup.group = theInputFileReader.ReadInt32();
				anAnimGroup.index = theInputFileReader.ReadInt32();
				theMdlFileData.theAnimGroups.Add(anAnimGroup);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	public void ReadSequences()
	{
		if (theMdlFileData.localSequenceCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.localSequenceOffset, SeekOrigin.Begin);
			theMdlFileData.theSequenceDescs = new List<SourceMdlSequenceDesc37>();
			int num = theMdlFileData.localSequenceCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long seqInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlSequenceDesc37 aSeqDesc = new SourceMdlSequenceDesc37();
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
				aSeqDesc.blendOffset = theInputFileReader.ReadInt32();
				aSeqDesc.sequenceGroup = theInputFileReader.ReadInt32();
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
				aSeqDesc.entryNodeIndex = theInputFileReader.ReadInt32();
				aSeqDesc.exitNodeIndex = theInputFileReader.ReadInt32();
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
				int num2 = aSeqDesc.unused.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aSeqDesc.unused[x] = theInputFileReader.ReadInt32();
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
				ReadPoseKeys(seqInputFileStreamPosition, aSeqDesc);
				ReadEvents(seqInputFileStreamPosition, aSeqDesc);
				ReadAutoLayers(seqInputFileStreamPosition, aSeqDesc);
				ReadMdlAnimBoneWeights(seqInputFileStreamPosition, aSeqDesc);
				ReadSequenceIkLocks(seqInputFileStreamPosition, aSeqDesc);
				ReadMdlAnimIndexes(seqInputFileStreamPosition, aSeqDesc);
				ReadSequenceKeyValues(seqInputFileStreamPosition, aSeqDesc);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadSequenceGroups()
	{
		if (theMdlFileData.sequenceGroupCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.sequenceGroupOffset, SeekOrigin.Begin);
			theMdlFileData.theSequenceGroups = new List<SourceMdlSequenceGroup37>();
			theMdlFileData.theIncludeModelFileNames = new List<string>();
			int num = theMdlFileData.sequenceGroupCount - 1;
			for (int sequenceGroupIndex = 0; sequenceGroupIndex <= num; sequenceGroupIndex++)
			{
				long sequenceGroupInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlSequenceGroup37 aSequenceGroup = new SourceMdlSequenceGroup37();
				aSequenceGroup.nameOffset = theInputFileReader.ReadInt32();
				aSequenceGroup.fileNameOffset = theInputFileReader.ReadInt32();
				aSequenceGroup.cacheOffset = theInputFileReader.ReadInt32();
				aSequenceGroup.data = theInputFileReader.ReadInt32();
				theMdlFileData.theSequenceGroups.Add(aSequenceGroup);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aSequenceGroup.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(sequenceGroupInputFileStreamPosition + aSequenceGroup.nameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aSequenceGroup.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aSequenceGroup.theName = "";
				}
				if (aSequenceGroup.fileNameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(sequenceGroupInputFileStreamPosition + aSequenceGroup.fileNameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aSequenceGroup.theFileName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aSequenceGroup.theFileName = "";
				}
				if (Operators.CompareString(aSequenceGroup.theName, "shared_animation", TextCompare: false) == 0)
				{
					theMdlFileData.theIncludeModelFileNames.Add(aSequenceGroup.theFileName);
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadTransitions()
	{
		if (theMdlFileData.transitionCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.transitionOffset, SeekOrigin.Begin);
			theMdlFileData.theTransitions = new List<List<int>>();
			int num = theMdlFileData.transitionCount - 1;
			for (int entryNodeIndex = 0; entryNodeIndex <= num; entryNodeIndex++)
			{
				List<int> exitNodeTransitions = new List<int>();
				int num2 = theMdlFileData.transitionCount - 1;
				for (int exitNodeIndex = 0; exitNodeIndex <= num2; exitNodeIndex++)
				{
					int aTransitionValue = theInputFileReader.ReadByte();
					exitNodeTransitions.Add(aTransitionValue);
				}
				theMdlFileData.theTransitions.Add(exitNodeTransitions);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	public void ReadLocalAnimationDescs()
	{
		if (theMdlFileData.animationCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.animationOffset, SeekOrigin.Begin);
			theMdlFileData.theAnimationDescs = new List<SourceMdlAnimationDesc37>();
			int num = theMdlFileData.animationCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long animationDescInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlAnimationDesc37 anAnimationDesc = new SourceMdlAnimationDesc37();
				anAnimationDesc.nameOffset = theInputFileReader.ReadInt32();
				anAnimationDesc.fps = theInputFileReader.ReadSingle();
				anAnimationDesc.flags = theInputFileReader.ReadInt32();
				anAnimationDesc.frameCount = theInputFileReader.ReadInt32();
				anAnimationDesc.movementCount = theInputFileReader.ReadInt32();
				anAnimationDesc.movementOffset = theInputFileReader.ReadInt32();
				anAnimationDesc.bbMin.x = theInputFileReader.ReadSingle();
				anAnimationDesc.bbMin.y = theInputFileReader.ReadSingle();
				anAnimationDesc.bbMin.z = theInputFileReader.ReadSingle();
				anAnimationDesc.bbMax.x = theInputFileReader.ReadSingle();
				anAnimationDesc.bbMax.y = theInputFileReader.ReadSingle();
				anAnimationDesc.bbMax.z = theInputFileReader.ReadSingle();
				anAnimationDesc.animOffset = theInputFileReader.ReadInt32();
				anAnimationDesc.ikRuleCount = theInputFileReader.ReadInt32();
				anAnimationDesc.ikRuleOffset = theInputFileReader.ReadInt32();
				int num2 = anAnimationDesc.unused.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					anAnimationDesc.unused[x] = theInputFileReader.ReadInt32();
				}
				theMdlFileData.theAnimationDescs.Add(anAnimationDesc);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (anAnimationDesc.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(animationDescInputFileStreamPosition + anAnimationDesc.nameOffset, SeekOrigin.Begin);
					anAnimationDesc.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
					if (theMdlFileData.theFirstAnimationDesc == null && Operators.CompareString(Conversions.ToString(anAnimationDesc.theName[0]), "@", TextCompare: false) != 0)
					{
						theMdlFileData.theFirstAnimationDesc = anAnimationDesc;
					}
					if (Operators.CompareString(Conversions.ToString(anAnimationDesc.theName[0]), "@", TextCompare: false) == 0)
					{
						anAnimationDesc.theName = anAnimationDesc.theName.Remove(0, 1);
					}
				}
				else
				{
					anAnimationDesc.theName = "";
				}
				ReadAnimations(animationDescInputFileStreamPosition, anAnimationDesc);
				ReadMdlMovements(animationDescInputFileStreamPosition, anAnimationDesc);
				ReadMdlIkRules(animationDescInputFileStreamPosition, anAnimationDesc);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadBodyParts()
	{
		if (theMdlFileData.bodyPartCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.bodyPartOffset, SeekOrigin.Begin);
			theMdlFileData.theBodyParts = new List<SourceMdlBodyPart37>();
			int num = theMdlFileData.bodyPartCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long bodyPartInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlBodyPart37 aBodyPart = new SourceMdlBodyPart37();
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
				ReadModels(bodyPartInputFileStreamPosition, aBodyPart);
				if (i == theMdlFileData.bodyPartCount - 1)
				{
					FileManager.Align(theInputFileReader, theInputFileReader.BaseStream.Position - 1, 4);
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadFlexDescs()
	{
		if (theMdlFileData.flexDescCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.flexDescOffset, SeekOrigin.Begin);
			theMdlFileData.theFlexDescs = new List<SourceMdlFlexDesc>();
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
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadFlexControllers()
	{
		if (theMdlFileData.flexControllerCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.flexControllerOffset, SeekOrigin.Begin);
			theMdlFileData.theFlexControllers = new List<SourceMdlFlexController>();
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
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aFlexController.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			if (theMdlFileData.theFlexControllers.Count > 0)
			{
				theMdlFileData.theModelCommandIsUsed = true;
			}
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadFlexRules()
	{
		if (theMdlFileData.flexRuleCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.flexRuleOffset, SeekOrigin.Begin);
			theMdlFileData.theFlexRules = new List<SourceMdlFlexRule>();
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
				ReadFlexOps(flexRuleInputFileStreamPosition, aFlexRule);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			if (theMdlFileData.theFlexRules.Count > 0)
			{
				theMdlFileData.theModelCommandIsUsed = true;
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	public void ReadIkChains()
	{
		if (theMdlFileData.ikChainCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.ikChainOffset, SeekOrigin.Begin);
			theMdlFileData.theIkChains = new List<SourceMdlIkChain37>();
			int num = theMdlFileData.ikChainCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long ikChainInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlIkChain37 anIkChain = new SourceMdlIkChain37();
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
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadIkLocks()
	{
		if (theMdlFileData.localIkAutoPlayLockCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.localIkAutoPlayLockOffset, SeekOrigin.Begin);
			theMdlFileData.theIkLocks = new List<SourceMdlIkLock37>();
			int num = theMdlFileData.localIkAutoPlayLockCount - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlIkLock37 anIkLock = new SourceMdlIkLock37();
				anIkLock.chainIndex = theInputFileReader.ReadInt32();
				anIkLock.posWeight = theInputFileReader.ReadSingle();
				anIkLock.localQWeight = theInputFileReader.ReadSingle();
				theMdlFileData.theIkLocks.Add(anIkLock);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	public void ReadMouths()
	{
		if (theMdlFileData.mouthCount <= 0)
		{
			return;
		}
		checked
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
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	public void ReadPoseParamDescs()
	{
		if (theMdlFileData.localPoseParamaterCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.localPoseParameterOffset, SeekOrigin.Begin);
			theMdlFileData.thePoseParamDescs = new List<SourceMdlPoseParamDesc>();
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
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadTextures()
	{
		if (theMdlFileData.textureCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.textureOffset, SeekOrigin.Begin);
		theMdlFileData.theTextures = new List<SourceMdlTexture37>();
		checked
		{
			int num = theMdlFileData.textureCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long textureInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlTexture37 aTexture = new SourceMdlTexture37();
				aTexture.fileNameOffset = theInputFileReader.ReadInt32();
				aTexture.flags = theInputFileReader.ReadInt32();
				aTexture.width = theInputFileReader.ReadSingle();
				aTexture.height = theInputFileReader.ReadSingle();
				aTexture.worldUnitsPerU = theInputFileReader.ReadSingle();
				aTexture.worldUnitsPerV = theInputFileReader.ReadSingle();
				int num2 = aTexture.unknown.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aTexture.unknown[x] = theInputFileReader.ReadInt32();
				}
				theMdlFileData.theTextures.Add(aTexture);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aTexture.fileNameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(textureInputFileStreamPosition + aTexture.fileNameOffset, SeekOrigin.Begin);
					aTexture.theFileName = FileManager.ReadNullTerminatedString(theInputFileReader);
					aTexture.theFileName = FileManager.GetNormalizedPathFileName(aTexture.theFileName);
				}
				else
				{
					aTexture.theFileName = "";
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
		theInputFileReader.BaseStream.Seek(theMdlFileData.texturePathOffset, SeekOrigin.Begin);
		theMdlFileData.theTexturePaths = new List<string>();
		checked
		{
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
		theInputFileReader.BaseStream.Seek(theMdlFileData.skinOffset, SeekOrigin.Begin);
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

	public void PostProcess()
	{
		if (theMdlFileData.theBodyParts == null)
		{
			return;
		}
		foreach (SourceMdlBodyPart37 aBodyPart in theMdlFileData.theBodyParts)
		{
			foreach (SourceMdlModel37 aBodyModel in aBodyPart.theModels)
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
				foreach (SourceMdlMesh37 aMesh in aBodyModel.theMeshes)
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
				SourceMdlBodyPart37 aBodyPart = theMdlFileData.theBodyParts[bodyPartIndex];
				List<List<FlexFrame37>> flexDescToFlexFrames = new List<List<FlexFrame37>>();
				int num2 = theMdlFileData.theFlexDescs.Count - 1;
				for (int x = 0; x <= num2; x++)
				{
					List<FlexFrame37> flexFrameList = new List<FlexFrame37>();
					flexDescToFlexFrames.Add(flexFrameList);
				}
				aBodyPart.theFlexFrames = new List<FlexFrame37>();
				FlexFrame37 aFlexFrame = new FlexFrame37();
				aBodyPart.theFlexFrames.Add(aFlexFrame);
				if (aBodyPart.theModels == null || aBodyPart.theModels.Count <= 0)
				{
					continue;
				}
				int num3 = aBodyPart.theModels.Count - 1;
				for (int modelIndex = 0; modelIndex <= num3; modelIndex++)
				{
					SourceMdlModel37 aModel = aBodyPart.theModels[modelIndex];
					if (aModel.theMeshes != null && aModel.theMeshes.Count > 0)
					{
						int num4 = aModel.theMeshes.Count - 1;
						for (int meshIndex = 0; meshIndex <= num4; meshIndex++)
						{
							SourceMdlMesh37 aMesh = aModel.theMeshes[meshIndex];
							int meshVertexIndexStart = theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex].theMeshes[meshIndex].vertexIndexStart;
							if (aMesh.theFlexes == null || aMesh.theFlexes.Count <= 0)
							{
								continue;
							}
							int num5 = aMesh.theFlexes.Count - 1;
							for (int flexIndex = 0; flexIndex <= num5; flexIndex++)
							{
								SourceMdlFlex37 aFlex = aMesh.theFlexes[flexIndex];
								aFlexFrame = null;
								if (flexDescToFlexFrames[aFlex.flexDescIndex] != null)
								{
									int num6 = flexDescToFlexFrames[aFlex.flexDescIndex].Count - 1;
									for (int i = 0; i <= num6; i++)
									{
										FlexFrame37 searchedFlexFrame = flexDescToFlexFrames[aFlex.flexDescIndex][i];
										if (searchedFlexFrame.flexes[0].target0 == aFlex.target0 && searchedFlexFrame.flexes[0].target1 == aFlex.target1 && searchedFlexFrame.flexes[0].target2 == aFlex.target2 && searchedFlexFrame.flexes[0].target3 == aFlex.target3)
										{
											aFlexFrame = searchedFlexFrame;
											break;
										}
									}
								}
								if (aFlexFrame == null)
								{
									aFlexFrame = new FlexFrame37();
									aBodyPart.theFlexFrames.Add(aFlexFrame);
									aFlexFrame.bodyAndMeshVertexIndexStarts = new List<int>();
									aFlexFrame.flexes = new List<SourceMdlFlex37>();
									aFlexFrame.flexName = theMdlFileData.theFlexDescs[aFlex.flexDescIndex].theName;
									aFlexFrame.flexDescription = aFlexFrame.flexName;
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

	private void ReadAxisInterpBone(long boneInputFileStreamPosition, SourceMdlBone37 aBone)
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

	private void ReadQuatInterpBone(long boneInputFileStreamPosition, SourceMdlBone37 aBone)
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

	private void ReadHitboxes(long hitboxSetInputFileStreamPosition, SourceMdlHitboxSet37 aHitboxSet)
	{
		if (aHitboxSet.hitboxCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(hitboxSetInputFileStreamPosition + aHitboxSet.hitboxOffset, SeekOrigin.Begin);
			aHitboxSet.theHitboxes = new List<SourceMdlHitbox37>();
			int num = aHitboxSet.hitboxCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long hitboxInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlHitbox37 aHitbox = new SourceMdlHitbox37();
				aHitbox.boneIndex = theInputFileReader.ReadInt32();
				aHitbox.groupIndex = theInputFileReader.ReadInt32();
				aHitbox.boundingBoxMin.x = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMin.y = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMin.z = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMax.x = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMax.y = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMax.z = theInputFileReader.ReadSingle();
				aHitbox.nameOffset = theInputFileReader.ReadInt32();
				int num2 = aHitbox.unused.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aHitbox.unused[x] = theInputFileReader.ReadByte();
				}
				aHitboxSet.theHitboxes.Add(aHitbox);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aHitbox.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(aHitbox.nameOffset, SeekOrigin.Begin);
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

	private void ReadPoseKeys(long seqInputFileStreamPosition, SourceMdlSequenceDesc37 aSeqDesc)
	{
		if ((aSeqDesc.groupSize[0] <= 1 && aSeqDesc.groupSize[1] <= 1) || aSeqDesc.poseKeyOffset == 0)
		{
			return;
		}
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

	private void ReadEvents(long seqInputFileStreamPosition, SourceMdlSequenceDesc37 aSeqDesc)
	{
		if (aSeqDesc.eventCount <= 0 || aSeqDesc.eventOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.eventOffset, SeekOrigin.Begin);
			aSeqDesc.theEvents = new List<SourceMdlEvent37>();
			int num = aSeqDesc.eventCount - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceMdlEvent37 anEvent = new SourceMdlEvent37();
				anEvent.cycle = theInputFileReader.ReadSingle();
				anEvent.eventIndex = theInputFileReader.ReadInt32();
				anEvent.eventType = theInputFileReader.ReadInt32();
				int num2 = anEvent.options.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					anEvent.options[x] = theInputFileReader.ReadChar();
				}
				aSeqDesc.theEvents.Add(anEvent);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadAutoLayers(long seqInputFileStreamPosition, SourceMdlSequenceDesc37 aSeqDesc)
	{
		if (aSeqDesc.autoLayerCount <= 0 || aSeqDesc.autoLayerOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.autoLayerOffset, SeekOrigin.Begin);
			aSeqDesc.theAutoLayers = new List<SourceMdlAutoLayer37>();
			int num = aSeqDesc.autoLayerCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long autoLayerInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlAutoLayer37 anAutoLayer = new SourceMdlAutoLayer37();
				anAutoLayer.sequenceIndex = theInputFileReader.ReadInt32();
				anAutoLayer.flags = theInputFileReader.ReadInt32();
				anAutoLayer.influenceStart = theInputFileReader.ReadSingle();
				anAutoLayer.influencePeak = theInputFileReader.ReadSingle();
				anAutoLayer.influenceTail = theInputFileReader.ReadSingle();
				anAutoLayer.influenceEnd = theInputFileReader.ReadSingle();
				aSeqDesc.theAutoLayers.Add(anAutoLayer);
			}
		}
	}

	private void ReadMdlAnimBoneWeights(long seqInputFileStreamPosition, SourceMdlSequenceDesc37 aSeqDesc)
	{
		if (theMdlFileData.boneCount <= 0 || aSeqDesc.weightOffset <= 0)
		{
			return;
		}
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

	private void ReadSequenceIkLocks(long seqInputFileStreamPosition, SourceMdlSequenceDesc37 aSeqDesc)
	{
		if (aSeqDesc.ikLockCount <= 0 || aSeqDesc.ikLockOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.ikLockOffset, SeekOrigin.Begin);
			aSeqDesc.theIkLocks = new List<SourceMdlIkLock37>();
			int num = aSeqDesc.ikLockCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long lockInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlIkLock37 anIkLock = new SourceMdlIkLock37();
				anIkLock.chainIndex = theInputFileReader.ReadInt32();
				anIkLock.posWeight = theInputFileReader.ReadSingle();
				anIkLock.localQWeight = theInputFileReader.ReadSingle();
				aSeqDesc.theIkLocks.Add(anIkLock);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadMdlAnimIndexes(long seqInputFileStreamPosition, SourceMdlSequenceDesc37 aSeqDesc)
	{
		checked
		{
			if (aSeqDesc.groupSize[0] * aSeqDesc.groupSize[1] <= 0 || aSeqDesc.blendOffset == 0)
			{
				return;
			}
			{
				int animIndexCount = aSeqDesc.groupSize[0] * aSeqDesc.groupSize[1];
				theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.blendOffset, SeekOrigin.Begin);
				aSeqDesc.theAnimDescIndexes = new List<short>();
				int num = animIndexCount - 1;
				for (int j = 0; j <= num; j++)
				{
					long animIndexInputFileStreamPosition = theInputFileReader.BaseStream.Position;
					short anAnimIndex = theInputFileReader.ReadInt16();
					aSeqDesc.theAnimDescIndexes.Add(anAnimIndex);
					if (theMdlFileData.theAnimationDescs != null)
					{
						theMdlFileData.theAnimationDescs[anAnimIndex].theAnimIsLinkedToSequence = true;
						theMdlFileData.theAnimationDescs[anAnimIndex].theLinkedSequences.Add(aSeqDesc);
					}
				}
				long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
				FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
			}
		}
	}

	private void ReadSequenceKeyValues(long seqInputFileStreamPosition, SourceMdlSequenceDesc37 aSeqDesc)
	{
		checked
		{
			if (aSeqDesc.keyValueSize > 0 && aSeqDesc.keyValueOffset != 0)
			{
				{
					theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.keyValueOffset, SeekOrigin.Begin);
					aSeqDesc.theKeyValues = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
					FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
				}
			}
		}
	}

	private void ReadAnimations(long animationDescInputFileStreamPosition, SourceMdlAnimationDesc37 anAnimationDesc)
	{
		if (anAnimationDesc.animOffset <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(animationDescInputFileStreamPosition + anAnimationDesc.animOffset, SeekOrigin.Begin);
			long animationValuesEnd = 0L;
			anAnimationDesc.theAnimations = new List<SourceMdlAnimation37>();
			int num = theMdlFileData.theBones.Count - 1;
			long fileOffsetEnd = default;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				long animationInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlAnimation37 anAnimation = new SourceMdlAnimation37();
				anAnimation.flags = theInputFileReader.ReadInt32();
				if ((anAnimation.flags & 1) > 0)
				{
					anAnimation.animationValueOffsets[0] = theInputFileReader.ReadInt32();
					anAnimation.animationValueOffsets[1] = theInputFileReader.ReadInt32();
					anAnimation.animationValueOffsets[2] = theInputFileReader.ReadInt32();
				}
				else
				{
					anAnimation.position = new SourceVector();
					anAnimation.position.x = theInputFileReader.ReadSingle();
					anAnimation.position.y = theInputFileReader.ReadSingle();
					anAnimation.position.z = theInputFileReader.ReadSingle();
				}
				if ((anAnimation.flags & 2) > 0)
				{
					anAnimation.animationValueOffsets[3] = theInputFileReader.ReadInt32();
					anAnimation.animationValueOffsets[4] = theInputFileReader.ReadInt32();
					anAnimation.animationValueOffsets[5] = theInputFileReader.ReadInt32();
					anAnimation.unused = theInputFileReader.ReadInt32();
				}
				else
				{
					anAnimation.rotationQuat = new SourceQuaternion();
					anAnimation.rotationQuat.x = theInputFileReader.ReadSingle();
					anAnimation.rotationQuat.y = theInputFileReader.ReadSingle();
					anAnimation.rotationQuat.z = theInputFileReader.ReadSingle();
					anAnimation.rotationQuat.w = theInputFileReader.ReadSingle();
				}
				anAnimationDesc.theAnimations.Add(anAnimation);
				fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if ((anAnimation.flags & 1) > 0)
				{
					ReadAnimationValues(animationInputFileStreamPosition, anAnimation, 0, anAnimationDesc.frameCount, ref animationValuesEnd);
					ReadAnimationValues(animationInputFileStreamPosition, anAnimation, 1, anAnimationDesc.frameCount, ref animationValuesEnd);
					ReadAnimationValues(animationInputFileStreamPosition, anAnimation, 2, anAnimationDesc.frameCount, ref animationValuesEnd);
				}
				if ((anAnimation.flags & 2) > 0)
				{
					ReadAnimationValues(animationInputFileStreamPosition, anAnimation, 3, anAnimationDesc.frameCount, ref animationValuesEnd);
					ReadAnimationValues(animationInputFileStreamPosition, anAnimation, 4, anAnimationDesc.frameCount, ref animationValuesEnd);
					ReadAnimationValues(animationInputFileStreamPosition, anAnimation, 5, anAnimationDesc.frameCount, ref animationValuesEnd);
					anAnimation.unused = theInputFileReader.ReadInt32();
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			if (animationValuesEnd > 0)
			{
				FileManager.Align(theInputFileReader, animationValuesEnd, 4);
			}
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadAnimationValues(long animationInputFileStreamPosition, SourceMdlAnimation37 anAnimation, int offsetIndex, int frameCount, ref long fileOffsetEnd)
	{
		if (anAnimation.animationValueOffsets[offsetIndex] <= 0)
		{
			return;
		}
		anAnimation.theAnimationValues[offsetIndex] = new List<SourceMdlAnimationValue10>();
		List<SourceMdlAnimationValue10> animValues = anAnimation.theAnimationValues[offsetIndex];
		checked
		{
			theInputFileReader.BaseStream.Seek(animationInputFileStreamPosition + anAnimation.animationValueOffsets[offsetIndex], SeekOrigin.Begin);
			int frameCountRemainingToBeChecked = frameCount;
			while (frameCountRemainingToBeChecked > 0)
			{
				SourceMdlAnimationValue10 animValue = new SourceMdlAnimationValue10();
				animValue.value = theInputFileReader.ReadInt16();
				byte currentTotal = animValue.total;
				if (currentTotal == 0)
				{
					break;
				}
				frameCountRemainingToBeChecked -= currentTotal;
				animValues.Add(animValue);
				byte validCount = animValue.valid;
				int num = validCount;
				for (int i = 1; i <= num; i++)
				{
					SourceMdlAnimationValue10 animValue2 = new SourceMdlAnimationValue10();
					animValue2.value = theInputFileReader.ReadInt16();
					animValues.Add(animValue2);
				}
			}
			fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
		}
	}

	private void ReadMdlMovements(long animInputFileStreamPosition, SourceMdlAnimationDesc37 anAnimationDesc)
	{
		if (anAnimationDesc.movementCount <= 0)
		{
			return;
		}
		checked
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
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadMdlIkRules(long animInputFileStreamPosition, SourceMdlAnimationDesc37 anAnimationDesc)
	{
		if (anAnimationDesc.ikRuleCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(animInputFileStreamPosition + anAnimationDesc.ikRuleOffset, SeekOrigin.Begin);
			anAnimationDesc.theIkRules = new List<SourceMdlIkRule37>();
			int num = anAnimationDesc.ikRuleCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long ikRuleInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlIkRule37 anIkRule = new SourceMdlIkRule37();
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
				anIkRule.weight = theInputFileReader.ReadSingle();
				anIkRule.group = theInputFileReader.ReadInt32();
				anIkRule.ikErrorIndexStart = theInputFileReader.ReadInt32();
				anIkRule.ikErrorOffset = theInputFileReader.ReadInt32();
				anIkRule.influenceStart = theInputFileReader.ReadSingle();
				anIkRule.influencePeak = theInputFileReader.ReadSingle();
				anIkRule.influenceTail = theInputFileReader.ReadSingle();
				anIkRule.influenceEnd = theInputFileReader.ReadSingle();
				anIkRule.commit = theInputFileReader.ReadSingle();
				anIkRule.contact = theInputFileReader.ReadSingle();
				anIkRule.pivot = theInputFileReader.ReadSingle();
				anIkRule.release = theInputFileReader.ReadSingle();
				if (double.IsNaN(anIkRule.influenceStart))
				{
					anIkRule.influenceStart = 0.0;
				}
				if (double.IsNaN(anIkRule.influencePeak))
				{
					anIkRule.influencePeak = 0.0;
				}
				if (double.IsNaN(anIkRule.influenceTail))
				{
					anIkRule.influenceTail = 0.0;
				}
				if (double.IsNaN(anIkRule.influenceEnd))
				{
					anIkRule.influenceEnd = 0.0;
				}
				if (double.IsNaN(anIkRule.contact))
				{
					anIkRule.contact = 0.0;
				}
				anAnimationDesc.theIkRules.Add(anIkRule);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadMdlIkErrors(ikRuleInputFileStreamPosition, anIkRule, anAnimationDesc.frameCount);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadMdlIkErrors(long ikRuleInputFileStreamPosition, SourceMdlIkRule37 anIkRule, int frameCount)
	{
		checked
		{
			int ikErrorCount = default;
			{
				int ikErrorStart = (int)Math.Round(anIkRule.influenceStart * (double)(frameCount - 1));
				int ikErrorEnd = (int)Math.Round(anIkRule.influenceEnd * (double)(frameCount - 1));
				ikErrorCount = ikErrorEnd - ikErrorStart + 1;
				if (ikErrorEnd >= frameCount)
				{
					ikErrorCount += 2;
				}
			}
			if (ikErrorCount <= 0)
			{
				return;
			}
			{
				theInputFileReader.BaseStream.Seek(ikRuleInputFileStreamPosition + anIkRule.ikErrorOffset, SeekOrigin.Begin);
				anIkRule.theIkErrors = new List<SourceMdlIkError37>();
				int num = ikErrorCount - 1;
				for (int j = 0; j <= num; j++)
				{
					SourceMdlIkError37 anIkError = new SourceMdlIkError37();
					anIkError.pos = new SourceVector();
					anIkError.pos.x = theInputFileReader.ReadSingle();
					anIkError.pos.y = theInputFileReader.ReadSingle();
					anIkError.pos.z = theInputFileReader.ReadSingle();
					anIkError.q = new SourceQuaternion();
					anIkError.q.x = theInputFileReader.ReadSingle();
					anIkError.q.y = theInputFileReader.ReadSingle();
					anIkError.q.z = theInputFileReader.ReadSingle();
					anIkError.q.w = theInputFileReader.ReadSingle();
					anIkRule.theIkErrors.Add(anIkError);
				}
			}
		}
	}

	private void ReadFlexOps(long flexRuleInputFileStreamPosition, SourceMdlFlexRule aFlexRule)
	{
		if (aFlexRule.opCount <= 0 || aFlexRule.opOffset == 0)
		{
			return;
		}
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
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadIkLinks(long ikChainInputFileStreamPosition, SourceMdlIkChain37 anIkChain)
	{
		if (anIkChain.linkCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(ikChainInputFileStreamPosition + anIkChain.linkOffset, SeekOrigin.Begin);
			anIkChain.theLinks = new List<SourceMdlIkLink37>();
			int num = anIkChain.linkCount - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceMdlIkLink37 anIkLink = new SourceMdlIkLink37();
				anIkLink.boneIndex = theInputFileReader.ReadInt32();
				anIkLink.contact.x = theInputFileReader.ReadSingle();
				anIkLink.contact.y = theInputFileReader.ReadSingle();
				anIkLink.contact.z = theInputFileReader.ReadSingle();
				anIkLink.limits.x = theInputFileReader.ReadSingle();
				anIkLink.limits.y = theInputFileReader.ReadSingle();
				anIkLink.limits.z = theInputFileReader.ReadSingle();
				anIkChain.theLinks.Add(anIkLink);
			}
		}
	}

	private void ReadModels(long bodyPartInputFileStreamPosition, SourceMdlBodyPart37 aBodyPart)
	{
		if (aBodyPart.modelCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(bodyPartInputFileStreamPosition + aBodyPart.modelOffset, SeekOrigin.Begin);
			aBodyPart.theModels = new List<SourceMdlModel37>();
			int num = aBodyPart.modelCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long modelInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlModel37 aModel = new SourceMdlModel37();
				aModel.name = theInputFileReader.ReadChars(aModel.name.Length);
				aModel.theName = new string(aModel.name).Trim(new char[1]);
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
				int num2 = aModel.unused.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aModel.unused[x] = theInputFileReader.ReadInt32();
				}
				aBodyPart.theModels.Add(aModel);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadEyeballs(modelInputFileStreamPosition, aModel);
				ReadMeshes(modelInputFileStreamPosition, aModel);
				ReadVertexes(modelInputFileStreamPosition, aModel);
				ReadTangents(modelInputFileStreamPosition, aModel);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadEyeballs(long modelInputFileStreamPosition, SourceMdlModel37 aModel)
	{
		if (aModel.eyeballCount <= 0 || aModel.eyeballOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.eyeballOffset, SeekOrigin.Begin);
			aModel.theEyeballs = new List<SourceMdlEyeball37>();
			int num = aModel.eyeballCount - 1;
			for (int eyeballIndex = 0; eyeballIndex <= num; eyeballIndex++)
			{
				long eyeballInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlEyeball37 anEyeball = new SourceMdlEyeball37();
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
				anEyeball.irisMaterial = theInputFileReader.ReadInt32();
				anEyeball.irisScale = theInputFileReader.ReadSingle();
				anEyeball.glintMaterial = theInputFileReader.ReadInt32();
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
				anEyeball.pitch[0] = theInputFileReader.ReadSingle();
				anEyeball.pitch[1] = theInputFileReader.ReadSingle();
				anEyeball.yaw[0] = theInputFileReader.ReadSingle();
				anEyeball.yaw[1] = theInputFileReader.ReadSingle();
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
				theMdlFileData.theModelCommandIsUsed = true;
			}
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	private void ReadMeshes(long modelInputFileStreamPosition, SourceMdlModel37 aModel)
	{
		if (aModel.meshCount <= 0 || aModel.meshOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.meshOffset, SeekOrigin.Begin);
			aModel.theMeshes = new List<SourceMdlMesh37>();
			int num = aModel.meshCount - 1;
			for (int meshIndex = 0; meshIndex <= num; meshIndex++)
			{
				long meshInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlMesh37 aMesh = new SourceMdlMesh37();
				aMesh.materialIndex = theInputFileReader.ReadInt32();
				aMesh.modelOffset = theInputFileReader.ReadInt32();
				aMesh.vertexCount = theInputFileReader.ReadInt32();
				aMesh.vertexIndexStart = theInputFileReader.ReadInt32();
				aMesh.flexCount = theInputFileReader.ReadInt32();
				aMesh.flexOffset = theInputFileReader.ReadInt32();
				aMesh.materialType = theInputFileReader.ReadInt32();
				aMesh.materialParam = theInputFileReader.ReadInt32();
				aMesh.id = theInputFileReader.ReadInt32();
				aMesh.center.x = theInputFileReader.ReadSingle();
				aMesh.center.y = theInputFileReader.ReadSingle();
				aMesh.center.z = theInputFileReader.ReadSingle();
				int num2 = aMesh.unused.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aMesh.unused[x] = theInputFileReader.ReadInt32();
				}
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

	private void ReadVertexes(long modelInputFileStreamPosition, SourceMdlModel37 aModel)
	{
		if (aModel.vertexCount <= 0 || aModel.vertexOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.vertexOffset, SeekOrigin.Begin);
			if (theMdlFileData.theVertexes == null)
			{
				theMdlFileData.theVertexes = new List<SourceMdlVertex37>();
			}
			aModel.theVertexes = new List<SourceMdlVertex37>();
			int num = aModel.vertexCount - 1;
			for (int vertexIndex = 0; vertexIndex <= num; vertexIndex++)
			{
				long vertexInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlVertex37 aVertex = new SourceMdlVertex37();
				aVertex.boneWeight.weight[0] = theInputFileReader.ReadSingle();
				aVertex.boneWeight.weight[1] = theInputFileReader.ReadSingle();
				aVertex.boneWeight.weight[2] = theInputFileReader.ReadSingle();
				aVertex.boneWeight.weight[3] = theInputFileReader.ReadSingle();
				aVertex.boneWeight.bone[0] = theInputFileReader.ReadInt16();
				aVertex.boneWeight.bone[1] = theInputFileReader.ReadInt16();
				aVertex.boneWeight.bone[2] = theInputFileReader.ReadInt16();
				aVertex.boneWeight.bone[3] = theInputFileReader.ReadInt16();
				aVertex.boneWeight.boneCount = theInputFileReader.ReadInt16();
				aVertex.boneWeight.material = theInputFileReader.ReadInt16();
				aVertex.boneWeight.firstRef = theInputFileReader.ReadInt16();
				aVertex.boneWeight.lastRef = theInputFileReader.ReadInt16();
				aVertex.position.x = theInputFileReader.ReadSingle();
				aVertex.position.y = theInputFileReader.ReadSingle();
				aVertex.position.z = theInputFileReader.ReadSingle();
				aVertex.normal.x = theInputFileReader.ReadSingle();
				aVertex.normal.y = theInputFileReader.ReadSingle();
				aVertex.normal.z = theInputFileReader.ReadSingle();
				aVertex.texCoordX = theInputFileReader.ReadSingle();
				aVertex.texCoordY = theInputFileReader.ReadSingle();
				aModel.theVertexes.Add(aVertex);
				theMdlFileData.theVertexes.Add(aVertex);
			}
		}
	}

	private void ReadTangents(long modelInputFileStreamPosition, SourceMdlModel37 aModel)
	{
		if (aModel.vertexCount <= 0 || aModel.tangentOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.tangentOffset, SeekOrigin.Begin);
			aModel.theTangents = new List<SourceVector4D>();
			int num = aModel.vertexCount - 1;
			for (int vertexIndex = 0; vertexIndex <= num; vertexIndex++)
			{
				long vertexInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVector4D aTangent = new SourceVector4D();
				aTangent.x = theInputFileReader.ReadSingle();
				aTangent.y = theInputFileReader.ReadSingle();
				aTangent.z = theInputFileReader.ReadSingle();
				aTangent.w = theInputFileReader.ReadSingle();
				aModel.theTangents.Add(aTangent);
			}
		}
	}

	private void ReadFlexes(long meshInputFileStreamPosition, SourceMdlMesh37 aMesh)
	{
		if (aMesh.flexCount <= 0 || aMesh.flexOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(meshInputFileStreamPosition + aMesh.flexOffset, SeekOrigin.Begin);
			aMesh.theFlexes = new List<SourceMdlFlex37>();
			int num = aMesh.flexCount - 1;
			for (int k = 0; k <= num; k++)
			{
				long flexInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlFlex37 aFlex = new SourceMdlFlex37();
				aFlex.flexDescIndex = theInputFileReader.ReadInt32();
				aFlex.target0 = theInputFileReader.ReadSingle();
				aFlex.target1 = theInputFileReader.ReadSingle();
				aFlex.target2 = theInputFileReader.ReadSingle();
				aFlex.target3 = theInputFileReader.ReadSingle();
				aFlex.vertCount = theInputFileReader.ReadInt32();
				aFlex.vertOffset = theInputFileReader.ReadInt32();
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

	private void ReadVertAnims(long flexInputFileStreamPosition, SourceMdlFlex37 aFlex)
	{
		if (aFlex.vertCount <= 0 || aFlex.vertOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(flexInputFileStreamPosition + aFlex.vertOffset, SeekOrigin.Begin);
			aFlex.theVertAnims = new List<SourceMdlVertAnim37>();
			int num = aFlex.vertCount - 1;
			for (int k = 0; k <= num; k++)
			{
				SourceMdlVertAnim37 aVertAnim = new SourceMdlVertAnim37();
				aVertAnim.index = theInputFileReader.ReadInt32();
				aVertAnim.delta.x = theInputFileReader.ReadSingle();
				aVertAnim.delta.y = theInputFileReader.ReadSingle();
				aVertAnim.delta.z = theInputFileReader.ReadSingle();
				aVertAnim.nDelta.x = theInputFileReader.ReadSingle();
				aVertAnim.nDelta.y = theInputFileReader.ReadSingle();
				aVertAnim.nDelta.z = theInputFileReader.ReadSingle();
				aFlex.theVertAnims.Add(aVertAnim);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}
}
